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

namespace Jube.Data.Query.ArchiveKeyReindexSql
{
    public static class ArchiveKeyReindexSql
    {
        public const string Classified = """
                                         classified as (
                                             select s.*,
                                                    case
                                                        when s."Text" is null then null
                                                        when s."ValueColumnId" = 2 then pg_input_is_valid(s."Text", 'integer')
                                                        when s."ValueColumnId" = 3 then pg_input_is_valid(s."Text", 'float8')
                                                        when s."ValueColumnId" = 5 then s."Text" ~ '^[0-9]{4}-[0-9]{2}-[0-9]{2}'
                                                                                        and pg_input_is_valid(s."Text", 'timestamptz')
                                                        when s."ValueColumnId" = 6 then case
                                                                                           when pg_input_is_valid(s."Text", 'float8')
                                                                                               then s."Text"::float8 > -9.2e18 and s."Text"::float8 < 9.2e18
                                                                                           else false end
                                                        else true
                                                        end as "Ok"
                                             from src s)
                                         """;

        public const string Typed = """
                                    typed as (
                                        select c."ReindexId", c."ProcessingTypeId", c."Key", c."Guid", c."Text", c."Ok",
                                               case when c."Ok" and c."ValueColumnId" = 1 then c."Text" end as "S",
                                               case when c."Ok" and c."ValueColumnId" = 2 then c."Text"::integer end as "I",
                                               case when c."Ok" and c."ValueColumnId" = 3 then c."Text"::float8 end as "F",
                                               case when c."Ok" and c."ValueColumnId" = 4
                                                        then (case when lower(c."Text") = 'true' or c."Text" = '1' then 1 else 0 end)::smallint end as "B",
                                               case when c."Ok" and c."ValueColumnId" = 5 then c."Text"::timestamptz at time zone 'UTC' end as "D",
                                               case when c."Ok" and c."ValueColumnId" = 6 then trunc(c."Text"::float8)::bigint end as "L"
                                        from classified c)
                                    """;

        public const string ExtractedText = """
                                            case when r."ExtractionId" = 2
                                                     then case when a."Json" #> r."JsonPath" is not null then 'true' end
                                                 else a."Json" #>> r."JsonPath" end
                                            """;
    }
}