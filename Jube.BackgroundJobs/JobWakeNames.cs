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

namespace Jube.BackgroundJobs
{
    public static class JobWakeNames
    {
        public const string FirstResponder = "FirstResponderJobs:Reports";
        public const string AskJoobyBenchmark = "AskJoobyBenchmarkJobs:Runs";
        public const string AdvancedAnalyticsTraining = "AdvancedAnalyticsTraining";
        public const string ExhaustiveTraining = "ExhaustiveTraining";
        public const string Reprocessing = "Reprocessing";
        public const string Backtest = "Backtest";
        public const string CaseKeyJournalTagJobs = "CaseKeyJournalJobs:TagJobs";
        public const string CaseTriageReplay = "CaseTriageReplayJobs:Replay";
        public const string SanctionEntryImport = "SanctionEntryImportJobs:Imports";
        public const string ArchiveKeyReindex = "ArchiveKeyReindexJobs:Reindex";
        public const string ExhaustiveInstanceDatasetUpload = "ExhaustiveInstanceDatasetUploadJobs:Uploads";
        public const string PreservationOperation = "PreservationOperationJobs:Operations";
        public const string ProcessOutbox = "ProcessOutbox";
        public const string ProcessWorker = "ProcessWorker";
        public const string UploadScanProbe = "UploadScanProbeJobs:Probe";
    }
}