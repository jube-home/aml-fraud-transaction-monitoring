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

using System;
using Jube.Data.Schema;
using LinqToDB.Mapping;
using MessagePack;

namespace Jube.Data.Poco
{
    [Table]
    [MessagePackObject]
    [TableComment(
        "A user account, with the hashed password and everything governing its expiry and lockout, and the role it holds. TokensValidFrom invalidates every token issued before it, which is how a session is revoked.")]
    [PrimaryKeyConstraint("PK_UserRegistry")]
    [ForeignKeyConstraint("FK_UserRegistry_ImportId_Import_Id", ["ImportId"], "Import", ["Id"])]
    [TableIndex("IX_UserRegistry_Guid", ["Guid"])]
    [TableIndex("IX_UserRegistry_ImportId", ["ImportId"])]
    [TableIndex("IX_UserRegistry_Name", ["Name"])]
    [TableIndex("IX_UserRegistry_Name_Active", ["Name", "Active"])]
    [TableIndex("IX_UserRegistry_RoleRegistryGuid", ["RoleRegistryGuid"])]
    [TableIndex("UX_UserRegistry_Name", ["(lower(\"Name\"))"], Unique = true,
        Predicate = "COALESCE(\"Deleted\", 0) = 0")]
    public class UserRegistry
    {
        [Column(Order = 1)]
        [ColumnType("integer")]
        [NotNull]
        [PrimaryKey]
        [Identity]
        [ColumnIdentity(IdentityGeneration.Always)]
        [Key(0)]
        public int Id { get; set; }

        [Column(Order = 19)]
        [ColumnType("uuid")]
        [Nullable]
        [Key(1)]
        public Guid Guid { get; set; }

        [Column(Order = 23)]
        [ColumnType("uuid")]
        [Nullable]
        [Key(2)]
        public Guid RoleRegistryGuid { get; set; }

        [Column(Order = 3)]
        [ColumnType("text")]
        [Nullable]
        [Key(3)]
        public string Email { get; set; }

        [Column(Order = 2)]
        [ColumnType("text")]
        [Nullable]
        [Key(4)]
        public string Name { get; set; }

        [Column(Order = 4)]
        [ColumnType("text")]
        [Nullable]
        [Key(5)]
        public string Password { get; set; }

        [Column(Order = 7)]
        [ColumnType("integer")]
        [Nullable]
        [Key(6)]
        public int FailedPasswordCount { get; set; }

        [Column(Order = 6)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(7)]
        public DateTime? PasswordCreatedDate { get; set; }

        [Column(Order = 10)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(8)]
        public DateTime? PasswordLockedDate { get; set; }

        [Column(Order = 5)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(9)]
        public DateTime? PasswordExpiryDate { get; set; }

        [Column(Order = 8)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(10)]
        public DateTime? LastLoginDate { get; set; }

        [Column(Order = 9)]
        [ColumnType("smallint")]
        [Nullable]
        [Key(11)]
        public byte? PasswordLocked { get; set; }

        [Column(Order = 12)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(12)]
        public DateTime? CreatedDate { get; set; }

        [Column(Order = 13)]
        [ColumnType("text")]
        [Nullable]
        [Key(13)]
        public string CreatedUser { get; set; }

        [Column(Order = 14)]
        [ColumnType("smallint")]
        [Nullable]
        [ColumnComment(
            "Soft-delete flag. Nullable smallint, not a boolean: a live row usually has NULL here rather than 0, and only a deleted row has 1. Always test (\"Deleted\" = 0 OR \"Deleted\" IS NULL) for live rows; testing \"Deleted\" = 0 alone silently returns nothing on live data.")]
        [Key(14)]
        public byte? Deleted { get; set; }

        [Column(Order = 15)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(15)]
        public DateTime? DeletedDate { get; set; }

        [Column(Order = 16)]
        [ColumnType("text")]
        [Nullable]
        [Key(16)]
        public string DeletedUser { get; set; }

        [Column(Order = 17)]
        [ColumnType("integer")]
        [Nullable]
        [Key(17)]
        public int? Version { get; set; }

        [Column(Order = 11)]
        [ColumnType("smallint")]
        [Nullable]
        [ColumnComment(
            "Whether the entry participates at runtime. Nullable smallint, not a boolean: 1 is active, 0 is inactive, and NULL means it was never set and is treated as inactive. Independent of \"Deleted\" -- an active row can still be deleted, and a live row can be inactive.")]
        [Key(18)]
        public byte? Active { get; set; }

        [Column(Order = 18)]
        [ColumnType("integer")]
        [Nullable]
        [Key(19)]
        public int? InheritedId { get; set; }

        [Association(ThisKey = "RoleRegistryGuid", OtherKey = "Guid", CanBeNull = false)]
        [Key(20)]
        public RoleRegistry RoleRegistry { get; set; }

        [Column(Order = 24)]
        [ColumnType("smallint")]
        [Nullable]
        [Key(21)]
        public byte? WirePasswordHash { get; set; }

        [Column(SkipOnInsert = true, SkipOnUpdate = true, Order = 20)]
        [ColumnType("integer")]
        [Nullable]
        [IgnoreMember]
        public int? ImportId { get; set; }

        [Column(SkipOnInsert = true, SkipOnUpdate = true, Order = 21)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [IgnoreMember]
        public DateTime? UpdatedDate { get; set; }

        [Column(SkipOnInsert = true, SkipOnUpdate = true, Order = 22)]
        [ColumnType("text")]
        [Nullable]
        [IgnoreMember]
        public string UpdatedUser { get; set; }

        [Column(SkipOnInsert = true, SkipOnUpdate = true, Order = 25)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [IgnoreMember]
        public DateTime? TokensValidFrom { get; set; }

        [Column(SkipOnInsert = true, SkipOnUpdate = true, Order = 26)]
        [ColumnType("text")]
        [Nullable]
        [ColumnComment(
            "The authenticator app secret for time based one time passwords (TOTP, RFC 6238), encrypted with AES-GCM under a key derived from MfaSecretEncryptionKey. Never returned by any API. Null when no authenticator has been set up. Present with a null TotpEnrolledDate while set up is pending the first valid code.")]
        [IgnoreMember]
        public string TotpSecret { get; set; }

        [Column(SkipOnInsert = true, SkipOnUpdate = true, Order = 27)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [ColumnComment(
            "When the user proved their authenticator by entering a valid code (UTC). Null while set up is pending or no authenticator exists.")]
        [IgnoreMember]
        public DateTime? TotpEnrolledDate { get; set; }

        [Column(SkipOnInsert = true, SkipOnUpdate = true, Order = 28)]
        [ColumnType("bigint")]
        [Nullable]
        [ColumnComment("The 30 second time step of the last accepted code, so that a code can never be used twice.")]
        [IgnoreMember]
        public long? TotpLastAcceptedStep { get; set; }

        [Column(SkipOnInsert = true, SkipOnUpdate = true, Order = 29)]
        [ColumnType("text")]
        [Nullable]
        [ColumnComment(
            "SHA-256 of the single use enrolment code an administrator issued so that this user can set up an authenticator app. Kept while the set up is pending, so that a user who did not finish can start again with the same code, and cleared in the statement that confirms the authenticator. Null when no code is outstanding, in which case set up is refused.")]
        [IgnoreMember]
        public string TotpEnrolmentCodeHash { get; set; }

        [Column(SkipOnInsert = true, SkipOnUpdate = true, Order = 30)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [ColumnComment(
            "When the single use enrolment code was issued. The code, and with it a pending authenticator secret, stops working once MfaTotpEnrolmentCodeLifetimeHours have passed. Cleared when the authenticator is confirmed. Null when no code is outstanding.")]
        [IgnoreMember]
        public DateTime? TotpEnrolmentCodeIssuedDate { get; set; }
    }
}