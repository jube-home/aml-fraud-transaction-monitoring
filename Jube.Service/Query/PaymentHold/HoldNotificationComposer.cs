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

using System.Net;
using Jube.Case;
using Jube.Data.Poco;
using Jube.Service.CaseDispatch;
using Jube.Service.Query.PaymentHold.Models;

namespace Jube.Service.Query.PaymentHold
{
    internal static class HoldNotificationComposer
    {
        private const int Email = 1;

        private static readonly string[] allowed = ["Hold.Name", "Hold.Elevation", "Hold.EntryGuid", "Decision.Action"];

        public static HoldNotificationMessage? Compose(EntityAnalysisModelReleaseHook hook, bool release,
            IReadOnlyDictionary<string, string?> values)
        {
            var body = release ? hook.ReleaseNotificationBody : hook.RefuseNotificationBody;

            if (hook.EnableNotification != 1 || string.IsNullOrWhiteSpace(body))
            {
                return null;
            }

            var type = hook.NotificationTypeId.GetValueOrDefault(Email);
            var sms = type != Email;
            var visible = values
                .Where(w => w.Key.StartsWith("Payload.", StringComparison.OrdinalIgnoreCase) ||
                            allowed.Contains(w.Key, StringComparer.OrdinalIgnoreCase))
                .ToDictionary(k => k.Key, v => v.Value, StringComparer.OrdinalIgnoreCase);

            var subject = release ? hook.ReleaseNotificationSubject : hook.RefuseNotificationSubject;

            return new HoldNotificationMessage(type,
                HoldNotificationDestination.Resolve(hook.NotificationDestination, visible, sms),
                EmailTarget.Subject(HookTokens.Replace(subject, visible, value => value)),
                HookTokens.Replace(body, visible, sms ? value => value : value => WebUtility.HtmlEncode(value)));
        }
    }
}
