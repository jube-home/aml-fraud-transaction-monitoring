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

using System.Collections.Generic;
using System.IO;
using System.Text;
using Jube.Engine.EntityAnalysisModelInvoke.Extraction;
using Jube.Engine.EntityAnalysisModelManager.EntityAnalysisModel.Models;
using Jube.Engine.EntityAnalysisModelManager.EntityAnalysisModel.Models.Models;
using Jube.Test.Infrastructure;
using EngineContext = Jube.Engine.EntityAnalysisModelInvoke.Context.Context;
using EntityAnalysisModel = Jube.Engine.EntityAnalysisModelManager.EntityAnalysisModel.EntityAnalysisModel;

namespace Jube.Test.Audit.Ingestion.Support
{
    public static class JsonExtraction
    {
        public static EntityAnalysisModel NewModel(params EntityAnalysisModelRequestXPath[] xPaths)
        {
            var model = new EntityAnalysisModel
            {
                References =
                {
                    EntryXPath = "$.TxnId",
                    EntryName = "TxnId",
                    ReferenceDateXpath = "$.TxnDateTime",
                    ReferenceDateName = "TxnDateTime",
                    ReferenceDatePayloadLocationTypeId = 1
                }
            };

            model.PublishSnapshot(new ModelSnapshotBuilder(model.Snapshot)
            {
                EntityAnalysisModelRequestXPaths = [.. xPaths]
            }.Build());

            return model;
        }

        public static EntityAnalysisModelRequestXPath XPath(string name, string path, int dataTypeId,
            bool reportTable = false, string? defaultValue = null)
        {
            return new EntityAnalysisModelRequestXPath
            {
                Name = name,
                XPath = path,
                DataTypeId = dataTypeId,
                ReportTable = reportTable,
                DefaultValue = defaultValue!
            };
        }

        public static EngineContext Extract(EntityAnalysisModel model, byte[] body,
            Dictionary<string, string>? settings = null)
        {
            var extractor = new EntityAnalysisModelJsonExtractor(model, new Dictionary<int, EntityAnalysisModel>(),
                TestDynamicEnvironment.Create(settings), TestLog.NoOp);

            return extractor.CreateContext(new MemoryStream(body));
        }

        public static EngineContext Extract(EntityAnalysisModel model, string json,
            Dictionary<string, string>? settings = null)
        {
            return Extract(model, Encoding.UTF8.GetBytes(json), settings);
        }
    }
}
