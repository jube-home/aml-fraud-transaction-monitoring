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

using System;
using Jube.Data.Query.CreateSchemaIfNotExistsQuery;
using Jube.Data.Query.GetApplicationSchemaStateQuery;
using Jube.Data.Schema;
using Jube.Data.Schema.Exceptions;
using Jube.Data.Schema.Models;
using log4net;
using Npgsql;

namespace Jube.App.Code
{
    public static class ApplicationSchemaStartup
    {
        private static readonly string[] otherConnectionStringKeys =
            ["ReportConnectionString", "PurgeConnectionString", "MigrationConnectionString"];

        public static ApplicationSchemaResolution Resolve(string connectionString)
        {
            return ApplicationSchemaResolver.Resolve(
                new GetApplicationSchemaStateQuery(connectionString).Execute());
        }

        public static void Publish(DynamicEnvironment.DynamicEnvironment dynamicEnvironment, ILog log)
        {
            try
            {
                ApplicationSchema.Name = Resolve(dynamicEnvironment.AppSettings("ConnectionString")).Schema;
            }
            catch (ApplicationSchemaStateException ex)
            {
                log.Error(ex.Message);

                throw;
            }

            if (log.IsInfoEnabled)
            {
                log.Info($"The application schema is {ApplicationSchema.Name}.");
            }
        }

        public static void PrepareForMigration(string connectionString, string settingName)
        {
            var resolution = Resolve(connectionString);

            ApplicationSchemaResolver.AssertAgrees(settingName, resolution, ApplicationSchema.Name);

            if (!resolution.IsNew)
            {
                return;
            }

            var state = new GetApplicationSchemaStateQuery(connectionString).Execute();

            if (!string.Equals(state.CurrentSchema, resolution.Schema, StringComparison.Ordinal))
            {
                new CreateSchemaIfNotExistsQuery(connectionString).Execute(resolution.Schema);
                state = new GetApplicationSchemaStateQuery(connectionString).Execute();
            }

            if (!string.Equals(state.CurrentSchema, resolution.Schema, StringComparison.Ordinal))
            {
                throw new ApplicationSchemaStateException(
                    $"The application schema is {resolution.Schema}, but the current schema of the {settingName} setting is {state.CurrentSchema ?? "empty"}. The database role needs USAGE on schema {resolution.Schema}.");
            }
        }

        public static void AssertOtherConnections(DynamicEnvironment.DynamicEnvironment dynamicEnvironment,
            ILog log)
        {
            foreach (var key in otherConnectionStringKeys)
            {
                var connectionString = dynamicEnvironment.AppSettings(key);

                if (string.IsNullOrWhiteSpace(connectionString))
                {
                    continue;
                }

                try
                {
                    ApplicationSchemaResolver.AssertAgrees(key, Resolve(connectionString), ApplicationSchema.Name);
                }
                catch (ApplicationSchemaStateException ex)
                {
                    var refusal = new ApplicationSchemaStateException($"{key}: {ex.Message}");
                    log.Error(refusal.Message);

                    throw refusal;
                }
                catch (Exception ex) when (ex is NpgsqlException or ArgumentException)
                {
                    log.Warn($"The schema of {key} could not be checked ({ex.GetType().Name}).");
                }
            }
        }

        public static void Refresh(DynamicEnvironment.DynamicEnvironment dynamicEnvironment)
        {
            var schema = Resolve(dynamicEnvironment.AppSettings("ConnectionString")).Schema;
            var report = dynamicEnvironment.AppSettings("ReportConnectionString");

            if (!string.IsNullOrWhiteSpace(report))
            {
                ApplicationSchemaResolver.AssertAgrees("ReportConnectionString", Resolve(report), schema);
            }

            ApplicationSchema.Name = schema;
        }
    }
}
