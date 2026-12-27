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
using System.Globalization;
using System.Linq;
using System.Linq.Expressions;
using System.Reflection;
using System.Threading.Tasks;
using Jube.Data.Context;
using Jube.Test.Schema.PocoSchema.Support;
using LinqToDB;
using LinqToDB.Async;
using LinqToDB.Data;
using LinqToDB.Mapping;

namespace Jube.Test.Schema.PocoSchema.Vector
{
    public static class VectorColumnObserver
    {
        private static readonly MethodInfo observeMethod =
            typeof(VectorColumnObserver).GetMethod(nameof(ObserveTypedAsync),
                BindingFlags.NonPublic | BindingFlags.Static)!;

        public static string VectorText()
        {
            return "[" + string.Join(",",
                Enumerable.Range(0, 1024).Select(i => (i / 1024d).ToString("R", CultureInfo.InvariantCulture))) + "]";
        }

        public static Task<VectorColumnProbe> ObserveAsync(DbContext db, Type type)
        {
            return (Task<VectorColumnProbe>)observeMethod.MakeGenericMethod(type).Invoke(null, [db])!;
        }

        private static async Task<VectorColumnProbe> ObserveTypedAsync<T>(DbContext db) where T : class, new()
        {
            var table = typeof(T).GetCustomAttribute<TableAttribute>()?.Name ?? typeof(T).Name;
            var embedding = typeof(T).GetProperty("Embedding")!;

            await db.BeginTransactionAsync().ConfigureAwait(false);

            try
            {
                await db.ExecuteAsync("SET LOCAL session_replication_role = replica").ConfigureAwait(false);

                var entity = new T();
                PocoRowFiller.Fill(entity);
                embedding.SetValue(entity, VectorText());

                var id = Convert.ToInt64(await db.InsertWithIdentityAsync(entity).ConfigureAwait(false),
                    CultureInfo.InvariantCulture);

                var nullAfterInsert = await db.ExecuteAsync<bool>(
                    $"SELECT \"Embedding\" IS NULL FROM \"{table}\" WHERE \"Id\" = {id}").ConfigureAwait(false);

                await db.ExecuteAsync($"UPDATE \"{table}\" SET \"Embedding\" = CAST(@v AS vector) WHERE \"Id\" = {id}",
                    new DataParameter("v", VectorText(), DataType.Text)).ConfigureAwait(false);

                var parameter = Expression.Parameter(typeof(T), "t");
                var key = typeof(T).GetProperty("Id")!;
                var idValue = Convert.ChangeType(id, key.PropertyType, CultureInfo.InvariantCulture);
                var byId = Expression.Lambda<Func<T, bool>>(
                    Expression.Equal(Expression.Property(parameter, key),
                        Expression.Constant(idValue, key.PropertyType)), parameter);

                var worked = true;
                string? read = null;
                var names = false;
                T? row = null;

                try
                {
                    var query = db.GetTable<T>().Where(byId);
                    names = query.ToSqlQuery().Sql.Contains("Embedding", StringComparison.Ordinal);
                    row = await query.FirstAsync().ConfigureAwait(false);
                    read = embedding.GetValue(row) as string;
                }
                catch (Exception exception) when (exception is not OutOfMemoryException)
                {
                    worked = false;
                }

                var untouched = false;

                if (row != null)
                {
                    await db.UpdateAsync(row).ConfigureAwait(false);

                    untouched = await db.ExecuteAsync<bool>(
                        $"SELECT \"Embedding\" IS NOT NULL FROM \"{table}\" WHERE \"Id\" = {id}").ConfigureAwait(false);
                }

                string projection;

                try
                {
                    var select =
                        Expression.Lambda<Func<T, string?>>(Expression.Property(parameter, embedding), parameter);
                    var value = await db.GetTable<T>().Where(byId).Select(select).FirstAsync().ConfigureAwait(false);
                    projection = value == null ? "null" : "string of " + value.Length + " characters";
                }
                catch (Exception ex) when (ex is not OutOfMemoryException)
                {
                    projection = "THROWS " + ex.GetType().Name;
                }

                return new VectorColumnProbe(nullAfterInsert, worked, read, names, untouched, projection);
            }
            finally
            {
                await db.RollbackTransactionAsync().ConfigureAwait(false);
            }
        }
    }
}