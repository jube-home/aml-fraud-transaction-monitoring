/* Copyright (C) 2022-present Jube Holdings Limited.
 *
 * This file is part of Jube™ software.

 * Jube™ is free software: you can redistribute it and/or modify it under the terms of the GNU Affero General Public License
 * as published by the Free Software Foundation, either version 3 of the License, or (at your option) any later version.
 * Jube™ is distributed in the hope that it will be useful, but WITHOUT ANY WARRANTY; without even the implied warranty
 * of MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE. See the GNU Affero General Public License for more details.

 * You should have received a copy of the GNU Affero General Public License along with Jube™. If not,
 * see <https://www.gnu.org/licenses/>.
 */

using System.Globalization;
using System.Net;
using Jube.Data.Context;
using Jube.Data.Repository;
using Jube.Data.Repository.Models;
using log4net;

namespace Jube.Service.Process
{
    public sealed class ProcessTaskEmailer(DbContext dbContext, int tenantRegistryId, ProcessTaskEmailOptions options, ILog log)
    {
        private const int MaximumSubjectNameCharacters = 120;

        public const int MaximumCreatedAgeHours = 24;

        public async Task<int> SendAsync(
            ProcessTaskEmailKind kind, string engineTaskId, string taskName, string processName, string? instruction,
            int? caseId, DateTime? dueUtc, IEnumerable<string> recipients, CancellationToken token)
        {
            if (!options.Enabled)
            {
                return 0;
            }

            var users = recipients.Where(r => !string.IsNullOrWhiteSpace(r)).Distinct(StringComparer.Ordinal).ToList();

            if (users.Count == 0)
            {
                return 0;
            }

            var addresses = await new CaseDigestRepository(dbContext).ListEmailsAsync(users, token)
                .ConfigureAwait(false);

            var repository = new ProcessTaskEmailRepository(dbContext, tenantRegistryId);
            var subject = Subject(kind, taskName);
            var body = Body(kind, taskName, processName, instruction, caseId, dueUtc);
            var sent = 0;

            foreach (var user in users)
            {
                if (!addresses.TryGetValue(user, out var address))
                {
                    continue;
                }

                var claim = await repository.TryClaimAsync(engineTaskId, user, kind, token).ConfigureAwait(false);

                if (claim is not { } id)
                {
                    continue;
                }

                bool ok;

                try
                {
                    ok = options.Send(address, subject, body);
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    log.Warn($"ProcessTaskEmailer: an email about task {engineTaskId} could not be sent ({ex.GetType().Name}).");
                    ok = false;
                }

                if (ok)
                {
                    sent++;
                }
                else
                {
                    await repository.SetStatusAsync(id, ProcessTaskEmailStatus.Failed, token).ConfigureAwait(false);
                }
            }

            return sent;
        }

        public static string Subject(ProcessTaskEmailKind kind, string taskName)
        {
            var name = SingleLine(taskName);

            return kind == ProcessTaskEmailKind.Overdue
                ? $"Jube: overdue, you must do this now: {name}"
                : $"Jube: you must now do this: {name}";
        }

        private static string SingleLine(string text)
        {
            var builder = new System.Text.StringBuilder(Math.Min(text.Length, MaximumSubjectNameCharacters));

            foreach (var character in text.Take(MaximumSubjectNameCharacters))
            {
                builder.Append(char.IsControl(character) ? ' ' : character);
            }

            return builder.ToString().Trim();
        }

        public string Body(
            ProcessTaskEmailKind kind, string taskName, string processName, string? instruction, int? caseId,
            DateTime? dueUtc)
        {
            var lead = kind == ProcessTaskEmailKind.Overdue
                ? "This is overdue and you must do it now"
                : "You must now do this";

            var parts = new List<string> { $"<p>{lead}: <strong>{WebUtility.HtmlEncode(taskName)}</strong></p>" };

            if (!string.IsNullOrWhiteSpace(instruction))
            {
                parts.Add($"<p>{WebUtility.HtmlEncode(instruction)}</p>");
            }

            parts.Add($"<p>It is a step of the process {WebUtility.HtmlEncode(processName)}.</p>");

            if (caseId is { } id)
            {
                parts.Add($"<p>It is about case {id}.</p>");
            }

            if (dueUtc is { } due)
            {
                parts.Add($"<p>Due: {due.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture)} UTC.</p>");
            }

            parts.Add(Link(caseId));

            return string.Concat(parts);
        }

        private string Link(int? caseId)
        {
            if (string.IsNullOrWhiteSpace(options.BaseUrl))
            {
                return "<p>Sign in to Jube to do it.</p>";
            }

            var root = options.BaseUrl.Trim().TrimEnd('/');
            var target = caseId is { } id ? $"{root}/cases/{id}" : $"{root}/tasks";
            var encoded = WebUtility.HtmlEncode(target);

            return $"<p><a href=\"{encoded}\">{encoded}</a></p>";
        }
    }
}
