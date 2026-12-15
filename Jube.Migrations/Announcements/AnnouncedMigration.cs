/* Copyright (C) 2022-present Jube Holdings Limited.
 *
 * This file is part of Jube™ software.
 *
 * Jube™ is free software: you can redistribute it and/or modify it under the terms of the GNU Affero General Public License
 * as published by the Free Software Foundation, either version 3 of the License, or (at your option) any later version.
 * Jube™ is distributed in the hope that it will be useful, but WITHOUT ANY WARRANTY; without even the implied warranty
 * of MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE. See the GNU Affero General Public License for more details.

 * You should have received a copy of the GNU Affero General Public License along with Jube™. If not,
 * see <https://www.gnu.org/licenses/>.
 */

using System.Diagnostics;
using System.Text.RegularExpressions;
using FluentMigrator;
using FluentMigrator.Infrastructure;

namespace Jube.Migrations.Announcements
{
    public abstract class AnnouncedMigration : Migration
    {
        private static readonly Regex wordBoundary =
            new("(?<=[a-z0-9])(?=[A-Z])|(?<=[A-Z])(?=[A-Z][a-z])", RegexOptions.Compiled,
                System.TimeSpan.FromSeconds(1));

        private static readonly System.TimeSpan progressInterval = System.TimeSpan.FromSeconds(10);

        private readonly Stopwatch sinceMessage = new();
        private IMigrationContext context;

        protected virtual string AnnouncedName => wordBoundary.Replace(GetType().Name, " ");

        protected virtual bool AnnouncesStartAndFinish => true;

        protected virtual bool WorksDuringUp => false;

        public override void GetUpExpressions(IMigrationContext migrationContext)
        {
            context = migrationContext;

            var elapsed = new Stopwatch();

            if (AnnouncesStartAndFinish)
            {
                if (WorksDuringUp)
                {
                    Start(elapsed);
                }
                else
                {
                    Queue(() => Start(elapsed));
                }
            }

            base.GetUpExpressions(migrationContext);

            if (AnnouncesStartAndFinish)
            {
                Queue(() => Write($"finished in {elapsed.Elapsed.TotalSeconds:F1} s."));
            }
        }

        protected void Stage(string message)
        {
            Queue(() => Write(message));
        }

        protected void Write(string message)
        {
            MigrationAnnouncer.Write($"{AnnouncedName} upgrade: {message}");
            sinceMessage.Restart();
        }

        protected void Progress(string message)
        {
            if (sinceMessage.IsRunning && sinceMessage.Elapsed < progressInterval)
            {
                return;
            }

            Write(message);
        }

        private void Start(Stopwatch elapsed)
        {
            elapsed.Restart();
            Write("starting.");
        }

        private void Queue(System.Action announce)
        {
            context?.Expressions.Add(new MigrationAnnouncementExpression(announce));
        }
    }
}