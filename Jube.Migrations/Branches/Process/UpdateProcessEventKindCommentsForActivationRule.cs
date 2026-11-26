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

using FluentMigrator;

namespace Jube.Migrations.Branches.Process
{
    [Migration(2026112201100000)]
    public class UpdateProcessEventKindCommentsForActivationRule : Migration
    {
        private const string Kinds =
            "The platform event: 1 case created, 2 case status changed, 3 case closed, 4 case note added, 5 case form submitted, 6 case assigned, 7 case escalated, 8 case checklist SLA breached, 9 case research recorded, 10 case diary changed, 11 case payment hold decided, 12 case macro run, 13 case override requested, 14 case reopened, 15 case override decided, 16 process task overdue, 17 activation rule matched.";

        public override void Up()
        {
            Comment("ProcessHook", "EventKindId", "The platform event the hook listens to. " + Kinds);
            Comment("ProcessOutbox", "EventKindId", Kinds);
            Comment("ProcessEmission", "EventKindId", Kinds);

            Comment("ProcessInstance", "StartedVia",
                "How the instance was started: ui, api or ask-jooby by a person, or activation-rule when an Activation Rule match started it. Null for a start made by a hook, a binding or a demonstration seed.");
        }

        public override void Down()
        {
        }

        private void Comment(string table, string column, string text)
        {
            var quoted = text.Replace("'", "''");

            Execute.Sql($"COMMENT ON COLUMN public.\"{table}\".\"{column}\" IS '{quoted}'");
        }
    }
}
