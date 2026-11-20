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

namespace Jube.Migrations.Branches.AskJooby
{
    [Migration(2026112010000000)]
    public class SeedAskJoobyEmbeddingFee : Migration
    {
        public override void Up()
        {
            Execute.Sql("""
                        INSERT INTO "AskJoobyEndpointFee"
                        ("EndpointKindId","Monday","Tuesday","Wednesday","Thursday","Friday","Saturday","Sunday",
                         "StartTimeOfDay","EndTimeOfDay","RateInputPerMillionTokens","RateCachedInputPerMillionTokens",
                         "RateOutputPerMillionTokens","CreatedDate","CreatedUser")
                        SELECT 2,true,true,true,true,true,true,true,'00:00:00','23:59:59',0.01,NULL,NULL,now(),'Administrator'
                        WHERE NOT EXISTS (SELECT 1 FROM "AskJoobyEndpointFee" WHERE "EndpointKindId" = 2);
                        """);
        }

        public override void Down()
        {
        }
    }
}
