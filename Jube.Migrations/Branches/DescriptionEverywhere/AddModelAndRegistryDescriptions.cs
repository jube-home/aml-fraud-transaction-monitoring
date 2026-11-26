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

namespace Jube.Migrations.Branches.DescriptionEverywhere
{
    using FluentMigrator;

    [Migration(2026112011400000)]
    public class AddModelAndRegistryDescriptions : DescriptionMigration
    {
        public override void Up()
        {
            AddDescription("EntityAnalysisModel", "Model", true);
            AddDescription("ExhaustiveSearchInstance", "Exhaustive Search Instance", true);
            AddDescription("VisualisationRegistry", "Visualisation Registry", true);
            AddDescription("VisualisationRegistryDatasource", "Visualisation Registry Datasource", true);
            AddDescription("GraphRegistry", "Graph Registry", true);
            AddDescription("RoleRegistry", "Role Registry", true);
            AddDescription("TenantRegistry", "Tenant Registry", true);
            AddDescription("VisualisationRegistryParameter", "Visualisation Registry Parameter", true);
            AddDescription("GraphRegistryEdge", "Graph Registry Edge", true);
        }

        public override void Down()
        {
        }
    }
}
