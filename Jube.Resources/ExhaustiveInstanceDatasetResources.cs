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
    public sealed class ExhaustiveInstanceDatasetResources
    {
        public const string PermissionDenied = nameof(PermissionDenied);
        public const string NotAuthenticated = nameof(NotAuthenticated);
        public const string NotFound = nameof(NotFound);
        public const string FileRequired = nameof(FileRequired);
        public const string FileNameInvalid = nameof(FileNameInvalid);
        public const string ContentTypeInvalid = nameof(ContentTypeInvalid);
        public const string NameRequired = nameof(NameRequired);
        public const string NameMaxLength = nameof(NameMaxLength);
        public const string NameAlreadyExists = nameof(NameAlreadyExists);
        public const string DatasetInUse = nameof(DatasetInUse);
        public const string AlreadyConfirmed = nameof(AlreadyConfirmed);
        public const string MappingColumnsRequired = nameof(MappingColumnsRequired);
        public const string MappingColumnCountMismatch = nameof(MappingColumnCountMismatch);
        public const string MappingColumnIndexInvalid = nameof(MappingColumnIndexInvalid);
        public const string MappingColumnIndexDuplicate = nameof(MappingColumnIndexDuplicate);
        public const string MappingNoVariables = nameof(MappingNoVariables);
        public const string MappingVariableNotNumeric = nameof(MappingVariableNotNumeric);
        public const string MappingVariableConstant = nameof(MappingVariableConstant);
        public const string MappingNameInvalid = nameof(MappingNameInvalid);
        public const string MappingNameDuplicate = nameof(MappingNameDuplicate);
        public const string MappingProcessingTypeInvalid = nameof(MappingProcessingTypeInvalid);
        public const string SourceLabelInvalid = nameof(SourceLabelInvalid);
        public const string JsonRequired = nameof(JsonRequired);
        public const string UploadTooLarge = nameof(UploadTooLarge);
        public const string UploadQueueFull = nameof(UploadQueueFull);
        public const string RowsNotCarried = nameof(RowsNotCarried);
    }
}