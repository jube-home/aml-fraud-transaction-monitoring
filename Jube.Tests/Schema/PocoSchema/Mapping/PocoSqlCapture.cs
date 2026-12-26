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
using System.Collections.Generic;
using System.Data.Common;
using System.Globalization;
using System.Linq;
using System.Linq.Expressions;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using Jube.Data.Context;
using LinqToDB;
using LinqToDB.Data;
using LinqToDB.DataProvider.PostgreSQL;
using LinqToDB.Mapping;
using Npgsql;

namespace Jube.Test.Schema.PocoSchema.Mapping
{
    public static class PocoSqlCapture
    {
        public static readonly string[] Operations =
        [
            "Insert", "InsertWithIdentity", "Update", "SelectAll", "SelectByKey", "BulkCopy", "BulkCopyMultipleRows",
            "BulkCopyProviderSpecific", "InsertOrReplace"
        ];

        private static readonly Regex literal = new(
            @"'\d{4}-\d\d-\d\d[ T]\d\d:\d\d:\d\d(\.\d+)?'|'[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}'",
            RegexOptions.Compiled, TimeSpan.FromSeconds(1));

        public static string ConnectionString { get; } =
            Environment.GetEnvironmentVariable("JubeTestConnectionString") ?? string.Empty;

        public static DbContext Open(List<string> log)
        {
            var options = new DataOptions()
                .UseConnectionFactory(PostgreSQLTools.GetDataProvider(PostgreSQLVersion.v95),
                    _ => new NpgsqlConnection(ConnectionString))
                .WithOptions<PostgreSQLOptions>(o => o with { NormalizeTimestampData = false })
                .UseTracing(System.Diagnostics.TraceLevel.Verbose, info =>
                {
                    if (info.TraceInfoStep != TraceInfoStep.BeforeExecute)
                    {
                        return;
                    }

                    var parameters = info.Command == null
                        ? string.Empty
                        : string.Join("; ", info.Command.Parameters.Cast<DbParameter>().Select(p =>
                            $"{p.ParameterName}:{(p is NpgsqlParameter n ? n.NpgsqlDbType.ToString() : p.DbType.ToString())}"));

                    var sql = info.SqlText.Split('\n').Where(l => !l.StartsWith("DECLARE", StringComparison.Ordinal) &&
                                                                  !l.StartsWith("SET ", StringComparison.Ordinal))
                        .ToList();

                    log.Add(string.Join("\n", sql).Trim() + "\nPARAMS " + parameters);
                });

            return new DbContext(new DataOptions<DbContext>(options));
        }

        public static Dictionary<string, string> Capture(Type type)
        {
            return (Dictionary<string, string>)typeof(PocoSqlCapture).GetMethod(nameof(CaptureOf),
                    BindingFlags.NonPublic | BindingFlags.Static)!
                .MakeGenericMethod(type).Invoke(null, null)!;
        }

        public static string Digest(string statement)
        {
            return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(statement)))[..16].ToLowerInvariant();
        }

        public static object Entity(Type type)
        {
            var entity = Activator.CreateInstance(type)!;

            foreach (var property in type.GetProperties(BindingFlags.Public | BindingFlags.Instance)
                         .Where(p => p.SetMethod != null && p.GetCustomAttribute<ColumnAttribute>() != null &&
                                     p.GetCustomAttribute<NotColumnAttribute>() == null &&
                                     p.GetCustomAttribute<AssociationAttribute>() == null))
            {
                var value = Value(property.PropertyType, property.Name);

                if (value != null)
                {
                    property.SetValue(entity, value);
                }
            }

            return entity;
        }

        private static object? Value(Type type, string name)
        {
            var underlying = Nullable.GetUnderlyingType(type) ?? type;

            if (underlying == typeof(string))
            {
                return name.Contains("Json", StringComparison.Ordinal) ||
                       name is "Bins" or "Parameters" or "Pinned" or "Statistics" or "Content"
                    ? "{}"
                    : "x";
            }

            if (underlying == typeof(Guid))
            {
                return Guid.Parse("11111111-2222-3333-4444-555555555555");
            }

            if (underlying == typeof(DateTime))
            {
                return new DateTime(2026, 1, 2, 3, 4, 5, DateTimeKind.Unspecified);
            }

            if (underlying == typeof(bool))
            {
                return true;
            }

            if (underlying.IsEnum)
            {
                return Enum.GetValues(underlying).GetValue(0);
            }

            if (underlying == typeof(byte[]))
            {
                return new byte[] { 1, 2, 3 };
            }

            if (underlying.IsArray)
            {
                var element = underlying.GetElementType()!;
                var array = Array.CreateInstance(element, 1);

                array.SetValue(Value(element, name), 0);

                return array;
            }

            if (underlying == typeof(char))
            {
                return 'x';
            }

            if (underlying == typeof(TimeSpan))
            {
                return TimeSpan.FromSeconds(1);
            }

            if (underlying.IsPrimitive || underlying == typeof(decimal))
            {
                return Convert.ChangeType(1, underlying, CultureInfo.InvariantCulture);
            }

            return null;
        }

        private static Dictionary<string, string> CaptureOf<T>() where T : class, new()
        {
            var results = new Dictionary<string, string>(StringComparer.Ordinal);

            Step("Insert", c => c.Insert(Make()));
            Step("InsertWithIdentity", c => c.InsertWithIdentity(Make()));
            Step("Update", c => c.Update(Make()));
            Step("SelectAll", c => _ = c.GetTable<T>().Take(1).ToList());
            Step("SelectByKey", KeyedSelect<T>);
            Step("BulkCopy", c => c.BulkCopy([Make()]));
            Step("BulkCopyMultipleRows",
                c => c.BulkCopy(new BulkCopyOptions { BulkCopyType = BulkCopyType.MultipleRows }, [Make()]));
            Step("BulkCopyProviderSpecific",
                c => c.BulkCopy(new BulkCopyOptions { BulkCopyType = BulkCopyType.ProviderSpecific }, [Make()]));

            Step("InsertOrReplace", c => c.InsertOrReplace(Make()));

            if (typeof(T) == typeof(Jube.Data.Poco.HashCacheAssemblyInstanceEntry))
            {
                Step("RepositoryInsertOrUpdate", c =>
                    new Jube.Data.Repository.HashCacheAssemblyInstanceEntryRepository(c)
#pragma warning disable VSTHRD002
                        .UpsertAsync((Jube.Data.Poco.HashCacheAssemblyInstanceEntry)(object)Make()).GetAwaiter()
                        .GetResult());
#pragma warning restore VSTHRD002
            }

            return results;

            void Step(string name, Action<DbContext> action)
            {
                var log = new List<string>();

                using var connection = Open(log);

                try
                {
                    connection.BeginTransaction();

                    action(connection);
                }
                catch (Exception exception) when (exception is not OutOfMemoryException)
                {
                    if (exception is not PostgresException)
                    {
                        log.Add("EXCEPTION " + exception.GetType().Name + ": " + exception.Message.Split('\n')[0]);
                    }
                }
                finally
                {
                    try
                    {
                        connection.RollbackTransaction();
                    }
                    catch (Exception exception) when (exception is not OutOfMemoryException)
                    {
                        connection.Close();
                    }
                }

                results[name] = literal.Replace(string.Join("\n", log), "'L'");
            }

            T Make() => (T)Entity(typeof(T));
        }

        private static void KeyedSelect<T>(DbContext context) where T : class
        {
            var entity = context.MappingSchema.GetEntityDescriptor(typeof(T));
            var key = entity.Columns.FirstOrDefault(c => c.IsPrimaryKey) ?? entity.Columns[0];

            var parameter = Expression.Parameter(typeof(T), "x");
            var underlying = Nullable.GetUnderlyingType(key.MemberType) ?? key.MemberType;
            var property = typeof(Sql).GetMethods()
                .Single(m => m is { Name: "Property", IsGenericMethodDefinition: true }).MakeGenericMethod(underlying);
            var value = Expression.Constant(Value(underlying, key.MemberName) ?? Activator.CreateInstance(underlying),
                underlying);

            var body = Expression.Equal(Expression.Call(property, parameter, Expression.Constant(key.MemberName)),
                value);
            var predicate = Expression.Lambda<Func<T, bool>>(body, parameter);

            _ = context.GetTable<T>().Where(predicate).ToList();
        }
    }
}