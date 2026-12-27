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

namespace Jube.Test.Schema.PocoSchema.OddTypes
{
    public static class OddTypeObserver
    {
        private static readonly MethodInfo observeMethod =
            typeof(OddTypeObserver).GetMethod(nameof(ObserveTypedAsync), BindingFlags.NonPublic | BindingFlags.Static)!;

        public static Task<OddTypeObservation> ObserveAsync(DbContext db, OddTypeCase oddCase, object probe,
            bool rawText)
        {
            return (Task<OddTypeObservation>)observeMethod.MakeGenericMethod(oddCase.Type)
                .Invoke(null, [db, oddCase, probe, rawText])!;
        }

        private static async Task<OddTypeObservation> ObserveTypedAsync<T>(DbContext db, OddTypeCase oddCase,
            object probe, bool rawText) where T : class, new()
        {
            var table = typeof(T).GetCustomAttribute<TableAttribute>()?.Name ?? typeof(T).Name;
            var property = typeof(T).GetProperty(oddCase.Property)!;
            var label = $"{typeof(T).Name}.{oddCase.Property}";
            var input = rawText ? $"raw text '{probe}'" : $"{property.PropertyType.Name} {Describe(probe)}";

            await db.BeginTransactionAsync().ConfigureAwait(false);

            try
            {
                await db.ExecuteAsync("SET LOCAL session_replication_role = replica").ConfigureAwait(false);

                var entity = new T();
                PocoRowFiller.Fill(entity);

                if (!rawText)
                {
                    property.SetValue(entity, probe);
                }

                object id;

                try
                {
                    id = await db.InsertWithIdentityAsync(entity).ConfigureAwait(false);
                }
                catch (Exception ex) when (ex is not OutOfMemoryException)
                {
                    return new OddTypeObservation(label, input, false, Trim(ex), null, null, null, null);
                }

                if (rawText)
                {
                    await db.ExecuteAsync(
                        $"UPDATE \"{table}\" SET \"{oddCase.Property}\" = CAST(@v AS {oddCase.DatabaseType}) WHERE \"Id\" = @id",
                        new DataParameter("v", (string)probe, DataType.Text),
                        new DataParameter("id", Convert.ToInt64(id))).ConfigureAwait(false);
                }

                var stored = await db.ExecuteAsync<string>(
                        $"SELECT \"{oddCase.Property}\"::text FROM \"{table}\" WHERE \"Id\" = {Convert.ToInt64(id)}")
                    .ConfigureAwait(false);

                var read = await ReadAsync<T>(db, id, property).ConfigureAwait(false);

                var previous = CultureInfo.CurrentCulture;
                string underComma;

                try
                {
                    CultureInfo.CurrentCulture = new CultureInfo("de-DE");
                    underComma = await ReadAsync<T>(db, id, property).ConfigureAwait(false);
                }
                finally
                {
                    CultureInfo.CurrentCulture = previous;
                }

                var predicate =
                    rawText ? "not tried" : await PredicateAsync<T>(db, property, probe).ConfigureAwait(false);

                return new OddTypeObservation(label, input, true, null, stored, read, underComma, predicate);
            }
            finally
            {
                await db.RollbackTransactionAsync().ConfigureAwait(false);
            }
        }

        private static async Task<string> ReadAsync<T>(DbContext db, object id, PropertyInfo property) where T : class
        {
            try
            {
                var parameter = Expression.Parameter(typeof(T), "t");
                var key = typeof(T).GetProperty("Id")!;
                var idValue = Convert.ChangeType(id, key.PropertyType, CultureInfo.InvariantCulture);
                var body = Expression.Equal(Expression.Property(parameter, key),
                    Expression.Constant(idValue, key.PropertyType));
                var lambda = Expression.Lambda<Func<T, bool>>(body, parameter);
                var row = await db.GetTable<T>().Where(lambda).FirstAsync().ConfigureAwait(false);

                return Describe(property.GetValue(row));
            }
            catch (Exception ex) when (ex is not OutOfMemoryException)
            {
                return "THROWS " + Trim(ex);
            }
        }

        private static async Task<string> PredicateAsync<T>(DbContext db, PropertyInfo property, object probe)
            where T : class
        {
            try
            {
                var parameter = Expression.Parameter(typeof(T), "t");
                var holderType = typeof(OddTypeHolder<>).MakeGenericType(property.PropertyType);
                var holder = Activator.CreateInstance(holderType)!;
                holderType.GetProperty("Value")!.SetValue(holder, probe);

                var body = Expression.Equal(Expression.Property(parameter, property),
                    Expression.Property(Expression.Constant(holder), "Value"));

                var count = await db.GetTable<T>().Where(Expression.Lambda<Func<T, bool>>(body, parameter))
                    .CountAsync().ConfigureAwait(false);

                return $"works, {count} row(s)";
            }
            catch (Exception ex) when (ex is not OutOfMemoryException)
            {
                return "THROWS " + Trim(ex);
            }
        }

        private static string Describe(object? value)
        {
            return value switch
            {
                null => "null",
                DateTime date => $"{date:O} Kind={date.Kind}",
                double number => number.ToString("R", CultureInfo.InvariantCulture),
                _ => Convert.ToString(value, CultureInfo.InvariantCulture) ?? string.Empty
            };
        }

        private static string Trim(Exception ex)
        {
            var text = ex.GetType().Name + ": " + ex.Message.Replace("\n", " ");

            return text.Length > 160 ? text[..160] : text;
        }
    }
}