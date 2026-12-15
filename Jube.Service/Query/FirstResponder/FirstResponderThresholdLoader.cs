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

using Jube.Data.Context;
using Jube.Data.Repository;
using Jube.Service.Query.FirstResponder.Models;
using log4net;

namespace Jube.Service.Query.FirstResponder
{
    public static class FirstResponderThresholdLoader
    {
        public static async Task<FirstResponderThresholdSet?> LoadAsync(DbContext dbContext, ILog log,
            CancellationToken token)
        {
            try
            {
                var rows = await new FirstResponderThresholdRepository(dbContext, string.Empty).GetAsync(token)
                    .ConfigureAwait(false);

                return new FirstResponderThresholdSet(rows.Select(s =>
                    new FirstResponderThresholdOverride(s.Key, s.OverrideValue, s.Active == 1)));
            }
            catch (Exception ex) when (ex is not OperationCanceledException || !token.IsCancellationRequested)
            {
                log.Error(
                    "FirstResponderThresholdLoader: the threshold overrides could not be read, so every check uses its default.",
                    ex);

                return null;
            }
        }
    }
}