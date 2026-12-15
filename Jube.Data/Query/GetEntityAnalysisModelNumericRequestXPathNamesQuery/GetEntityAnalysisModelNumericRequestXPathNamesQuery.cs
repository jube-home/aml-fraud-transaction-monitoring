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

namespace Jube.Data.Query.GetEntityAnalysisModelNumericRequestXPathNamesQuery
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Context;
    using Poco;
    using Repository;

    public class GetEntityAnalysisModelNumericRequestXPathNamesQuery
    {
        private const int IntegerDataTypeId = 2;
        private const int FloatDataTypeId = 3;
        private readonly DbContext dbContext;
        private readonly int tenantRegistryId;

        public GetEntityAnalysisModelNumericRequestXPathNamesQuery(DbContext dbContext, string userName)
        {
            this.dbContext = dbContext;

            tenantRegistryId = this.dbContext.UserInTenant.Where(w => w.User == userName)
                .Select(s => s.TenantRegistryId).FirstOrDefault();
        }

        public async Task<IEnumerable<GetEntityAnalysisModelNumericRequestXPathNamesQueryDto>> ExecuteAsync(
            int entityAnalysisModelId,
            CancellationToken token = default)
        {
            var repository = new EntityAnalysisModelRequestXpathRepository(dbContext, tenantRegistryId);

            var rows = await repository
                .GetByEntityAnalysisModelIdByDataTypeAsync(entityAnalysisModelId, token, IntegerDataTypeId,
                    FloatDataTypeId)
                .ConfigureAwait(false);

            return Project(rows);
        }

        public static List<GetEntityAnalysisModelNumericRequestXPathNamesQueryDto> Project(
            IEnumerable<EntityAnalysisModelRequestXpath> rows)
        {
            return
            [
                .. rows
                    .Where(w => w.Active == 1 && w.DataTypeId is IntegerDataTypeId or FloatDataTypeId)
                    .Select(s => new GetEntityAnalysisModelNumericRequestXPathNamesQueryDto
                    {
                        Name = s.Name,
                        DataTypeId = s.DataTypeId.GetValueOrDefault()
                    })
                    .OrderBy(o => o.Name, StringComparer.Ordinal)
            ];
        }
    }
}