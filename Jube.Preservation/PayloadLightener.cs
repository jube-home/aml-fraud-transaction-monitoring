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

namespace Jube.Preservation
{
    using Models;
    using Newtonsoft.Json.Linq;

    public static class PayloadLightener
    {
        public static void Lighten(Payload payload)
        {
            foreach (var dataset in payload.ExhaustiveInstanceCsv ?? [])
            {
                dataset.Rows = [];
            }

            foreach (var dataset in payload.ExhaustiveInstanceJson ?? [])
            {
                dataset.Rows = [];
            }

            if (payload.ExhaustiveInstanceDatasetUploadFile is not null)
            {
                payload.ExhaustiveInstanceDatasetUploadFile = [];
            }

            foreach (var instance in (payload.EntityAnalysisModel ?? [])
                     .SelectMany(model => model.ExhaustiveSearchInstance ?? []))
            {
                if (instance.ExhaustiveSearchInstanceData is not null)
                {
                    instance.ExhaustiveSearchInstanceData = [];
                }

                foreach (var trial in instance.ExhaustiveSearchInstanceTrialInstance ?? [])
                {
                    if (trial.ExhaustiveSearchInstancePromotedTrialInstancePredictedActual is not null)
                    {
                        trial.ExhaustiveSearchInstancePromotedTrialInstancePredictedActual = [];
                    }
                }
            }
        }

        public static void Lighten(JObject payload)
        {
            foreach (var dataset in Objects(payload["ExhaustiveInstanceCsv"])
                         .Concat(Objects(payload["ExhaustiveInstanceJson"])))
            {
                Empty(dataset, "Rows");
            }

            Empty(payload, "ExhaustiveInstanceDatasetUploadFile");

            foreach (var instance in Objects(payload["EntityAnalysisModel"])
                         .SelectMany(model => Objects(model["ExhaustiveSearchInstance"])))
            {
                Empty(instance, "ExhaustiveSearchInstanceData");

                foreach (var trial in Objects(instance["ExhaustiveSearchInstanceTrialInstance"]))
                {
                    Empty(trial, "ExhaustiveSearchInstancePromotedTrialInstancePredictedActual");
                }
            }
        }

        private static IEnumerable<JObject> Objects(JToken? token)
        {
            return token is JArray array ? array.OfType<JObject>() : [];
        }

        private static void Empty(JObject owner, string name)
        {
            if (owner[name] is JArray)
            {
                owner[name] = new JArray();
            }
        }
    }
}
