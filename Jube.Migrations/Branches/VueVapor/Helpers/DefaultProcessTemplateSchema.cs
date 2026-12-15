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

namespace Jube.Migrations.Branches.VueVapor.Helpers
{
    using FluentMigrator;

    public static class DefaultProcessTemplateSchema
    {
        public static void CreateTables(Migration migration)
        {
            migration.Create.Table("DefaultProcessDefinition")
                .WithColumn("Id").AsInt32().PrimaryKey().Identity()
                .WithColumn("Guid").AsGuid().NotNullable()
                .WithColumn("Key").AsString(64).NotNullable()
                .WithColumn("KindId").AsInt16().NotNullable()
                .WithColumn("ProcessTypeId").AsInt16().Nullable()
                .WithColumn("Name").AsString(100).NotNullable()
                .WithColumn("Description").AsString(900).NotNullable()
                .WithColumn("Content").AsString().NotNullable()
                .WithColumn("ContentHash").AsString(64).NotNullable()
                .WithColumn("GuardVersion").AsInt32().NotNullable()
                .WithColumn("HistoryTimeToLiveDays").AsInt32().Nullable()
                .WithColumn("TopicsJson").AsString().Nullable()
                .WithColumn("CalledKeysJson").AsString().Nullable()
                .WithColumn("DecisionKeysJson").AsString().Nullable()
                .WithColumn("RunAsUser").AsString(255).Nullable()
                .WithColumn("SortOrder").AsInt32().NotNullable().WithDefaultValue(0)
                .WithColumn("CreatedDate").AsDateTime().NotNullable()
                .WithColumn("CreatedUser").AsString(255).NotNullable()
                .WithColumn("Deleted").AsInt16().NotNullable().WithDefaultValue(0)
                .WithColumn("DeletedDate").AsDateTime().Nullable()
                .WithColumn("DeletedUser").AsString(255).Nullable();

            migration.Create.Index("UX_DefaultProcessDefinition_Guid").OnTable("DefaultProcessDefinition")
                .OnColumn("Guid").Ascending().WithOptions().Unique();
            migration.Create.Index("UX_DefaultProcessDefinition_Kind_Key").OnTable("DefaultProcessDefinition")
                .OnColumn("KindId").Ascending().OnColumn("Key").Ascending().WithOptions().Unique();

            SchemaComment.OnTable(migration, "DefaultProcessDefinition",
                "A template of a ready-made BPMN process or DMN decision table the platform ships: the product copy of a ProcessDefinition and of its first approved ProcessDefinitionVersion, copied into a tenant when its administrator provisions the default processes. Global, so it holds no tenant, and written only when the database is migrated. The outputs of the deployment guard are stored with the document because the copy is SQL and the guard is code. A copy into a tenant carries the Guid of its template in ProcessDefinition.DefaultTemplateGuid.");
            SchemaComment.OnColumn(migration, "DefaultProcessDefinition", "Guid",
                "The stable identity of the template, the same on every install: the md5 of the template table name, the kind and the Key as a Guid, written as a literal in the seed.");
            SchemaComment.OnColumn(migration, "DefaultProcessDefinition", "Key",
                "The BPMN process id or DMN decision id the copy is known by, which other processes call it by, so it is never suffixed or translated. Also the stem of the localisation resource keys Key.Name and Key.Description.");
            SchemaComment.OnColumn(migration, "DefaultProcessDefinition", "KindId",
                "1 for a BPMN process, 2 for a DMN decision table. See ProcessDefinition.KindId.");
            SchemaComment.OnColumn(migration, "DefaultProcessDefinition", "ProcessTypeId",
                "What the process is for. See ProcessDefinition.ProcessTypeId. Null for a process with no type.");
            SchemaComment.OnColumn(migration, "DefaultProcessDefinition", "Name",
                "The English name the copy takes in a tenant when no localised name applies. Up to 100 characters.");
            SchemaComment.OnColumn(migration, "DefaultProcessDefinition", "Description",
                "The English description of what the process is for. The copy records it after the installer marker in the reason of its approved version. Up to 900 characters, so that with the installer marker it fits the reason column of a version.");
            SchemaComment.OnColumn(migration, "DefaultProcessDefinition", "Content",
                "The BPMN or DMN document itself, as text, exactly as the deployment guard accepted it.");
            SchemaComment.OnColumn(migration, "DefaultProcessDefinition", "ContentHash",
                "SHA-256 of Content as lower case hex, as the deployment guard computed it. A copy whose version hash differs from this is out of date and a reset replaces it.");
            SchemaComment.OnColumn(migration, "DefaultProcessDefinition", "GuardVersion",
                "The version of the deployment guard that accepted the document when the template was written.");
            SchemaComment.OnColumn(migration, "DefaultProcessDefinition", "HistoryTimeToLiveDays",
                "How many days the engine keeps the history of the instances of a copy, as the guard reported.");
            SchemaComment.OnColumn(migration, "DefaultProcessDefinition", "TopicsJson",
                "JSON array of the external task topics the document uses, as the guard reported.");
            SchemaComment.OnColumn(migration, "DefaultProcessDefinition", "CalledKeysJson",
                "JSON array of the process ids the document calls, as the guard reported. Every one is itself a template.");
            SchemaComment.OnColumn(migration, "DefaultProcessDefinition", "DecisionKeysJson",
                "JSON array of the decision ids the document refers to, as the guard reported. Every one is itself a template.");
            SchemaComment.OnColumn(migration, "DefaultProcessDefinition", "RunAsUser",
                "The Jube user the service tasks of a copy run as. Null for a decision table and for a process whose service tasks run as the person who started it.");
            SchemaComment.OnColumn(migration, "DefaultProcessDefinition", "SortOrder",
                "The order the templates are listed and copied in, ascending.");
            SchemaComment.OnColumn(migration, "DefaultProcessDefinition", "CreatedDate",
                "UTC. When the template row was written by the migration.");
            SchemaComment.OnColumn(migration, "DefaultProcessDefinition", "CreatedUser",
                "Always Administrator: templates are product data.");
            SchemaComment.OnColumn(migration, "DefaultProcessDefinition", "Deleted",
                "0 while the template is shipped, 1 once it has been withdrawn. A withdrawn template is not copied.");
            SchemaComment.OnColumn(migration, "DefaultProcessDefinition", "DeletedDate",
                "When the template was withdrawn, in UTC.");
            SchemaComment.OnColumn(migration, "DefaultProcessDefinition", "DeletedUser", "Who withdrew the template.");
        }
    }
}