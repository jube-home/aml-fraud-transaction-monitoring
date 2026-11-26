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

namespace Jube.Resources
{
    public sealed class AskJoobySettingServiceResources
    {
        public const string NotAuthenticated = nameof(NotAuthenticated);
        public const string ReadPermissionDenied = nameof(ReadPermissionDenied);
        public const string WritePermissionDenied = nameof(WritePermissionDenied);
        public const string VersionRequired = nameof(VersionRequired);
        public const string VersionNotFound = nameof(VersionNotFound);
        public const string VersionWasReset = nameof(VersionWasReset);
        public const string ChangeNoteMaxLength = nameof(ChangeNoteMaxLength);
        public const string SettingNotFound = nameof(SettingNotFound);
        public const string ValueNotAWholeNumber = nameof(ValueNotAWholeNumber);
        public const string ValueNotANumber = nameof(ValueNotANumber);
        public const string ValueNotTrueOrFalse = nameof(ValueNotTrueOrFalse);
        public const string ValueBelowMinimum = nameof(ValueBelowMinimum);
        public const string ValueAboveMaximum = nameof(ValueAboveMaximum);
        public const string ValueInvalid = nameof(ValueInvalid);
        public const string TenantNotFound = nameof(TenantNotFound);
        public const string EnvironmentOnly = nameof(EnvironmentOnly);
        public const string LandlordOnly = nameof(LandlordOnly);
        public const string TenantMayOnlyTighten = nameof(TenantMayOnlyTighten);
        public const string SourceGlobal = nameof(SourceGlobal);
        public const string SourceEnvironment = nameof(SourceEnvironment);
        public const string SourceDefault = nameof(SourceDefault);
        public const string ChangedBySomeoneElse = nameof(ChangedBySomeoneElse);
        public const string NothingToReset = nameof(NothingToReset);
    }
}
