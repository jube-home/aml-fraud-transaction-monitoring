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

    [Migration(2026112011100000)]
    public class AddModelChildDescriptions : DescriptionMigration
    {
        public override void Up()
        {
            AddDescription("EntityAnalysisModelActivationRule", "Activation Rule", true);
            AddDescription("EntityAnalysisModelAbstractionRule", "Abstraction Rule", true);
            AddDescription("EntityAnalysisModelAbstractionCalculation", "Abstraction Calculation", true);
            AddDescription("EntityAnalysisModelInlineFunction", "Inline Function", true);
            AddDescription("EntityAnalysisModelInlineScript", "Inline Script", true);
            AddDescription("EntityAnalysisModelReprocessingRule", "Reprocessing Rule", false);
            AddDescription("EntityAnalysisModelTtlCounter", "Ttl Counter", true);
            AddDescription("EntityAnalysisModelList", "List", true);
            AddDescription("EntityAnalysisModelDictionary", "Dictionary", true);
            AddDescription("EntityAnalysisModelTag", "Tag", true);
            AddDescription("EntityAnalysisModelSanction", "Sanction", true);
            AddDescription("EntityAnalysisModelRequestXpath", "Request X Path", true);
            AddDescription("EntityAnalysisModelHttpAdaptation", "Http Adaptation", true);
            AddDescription("EntityAnalysisModelResponseElevationRange", "Response Elevation Range", true);
            AddDescription("EntityAnalysisModelGraphRecall", "Graph Recall", true);
            AddDescription("EntityAnalysisModelSvirfd", "Svirfd", true);
        }

        public override void Down()
        {
        }
    }
}
