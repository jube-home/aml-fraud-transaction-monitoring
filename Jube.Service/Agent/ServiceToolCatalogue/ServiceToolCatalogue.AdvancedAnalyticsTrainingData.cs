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

using Jube.Service.Agent.Models;
using Jube.Service.Repository.AdvancedAnalyticsOperation;

namespace Jube.Service.Agent.ServiceToolCatalogue
{
    public static partial class ServiceToolCatalogue
    {
        static partial void AddAdvancedAnalyticsTrainingData(List<ServiceToolDescriptor> tools)
        {
            tools.AddRange(
            [
                new ServiceToolDescriptor(
                    "AdvancedAnalyticsTrainingDataPut", OperationKind.Write, false, false,
                    "Turns a cached table into the numeric training data a run reads, by named columns, and returns the cache pointer to submit against.",
                    AdvancedAnalyticsPermissionSpecifications.trainingOnly),
                new ServiceToolDescriptor(
                    "AdvancedAnalyticsTrainingDataDescribeArchive", OperationKind.Read, true, false,
                    "Says how many real transactions a model holds, how many carry each tag, and which columns can predict.",
                    AdvancedAnalyticsPermissionSpecifications.trainingOnly),
                new ServiceToolDescriptor(
                    "AdvancedAnalyticsTrainingDataPutFromArchive", OperationKind.Write, false, false,
                    "Prepares training data from a model's real archived transactions, classed by tags or by anomaly, and returns the cache pointer.",
                    AdvancedAnalyticsPermissionSpecifications.trainingOnly),
                new ServiceToolDescriptor(
                    "AdvancedAnalyticsTrainingDataScreen", OperationKind.Read, true, false,
                    "Names the predictors that never vary, may leak the class or move together, without returning rows.",
                    AdvancedAnalyticsPermissionSpecifications.trainingOnly),
                new ServiceToolDescriptor(
                    "AdvancedAnalyticsTrainingDataLabelByAnomaly", OperationKind.Write, false, false,
                    "Replaces the class of prepared training data with what anomaly detection finds unusual.",
                    AdvancedAnalyticsPermissionSpecifications.trainingOnly),
                new ServiceToolDescriptor(
                    "AdvancedAnalyticsTrainingDataSplit", OperationKind.Write, false, false,
                    "Splits prepared training data into train, validation and test rows that classifiers then use.",
                    AdvancedAnalyticsPermissionSpecifications.trainingOnly),
                new ServiceToolDescriptor(
                    "AdvancedAnalyticsTrainingDataBalance", OperationKind.Write, false, false,
                    "Samples the larger class of the train rows down to the smaller.",
                    AdvancedAnalyticsPermissionSpecifications.trainingOnly),
                new ServiceToolDescriptor(
                    "AdvancedAnalyticsTrainingDataBootstrap", OperationKind.Write, false, false,
                    "Adds synthetic rows of the smaller class to the train rows.",
                    AdvancedAnalyticsPermissionSpecifications.trainingOnly),
                new ServiceToolDescriptor(
                    "AdvancedAnalyticsTrainingDataGet", OperationKind.Read, true, false,
                    "Reports the shape, size and expiry of training data already put in the cache, or nothing when it has expired.",
                    AdvancedAnalyticsPermissionSpecifications.analyticsOnly)
            ]);
        }
    }
}