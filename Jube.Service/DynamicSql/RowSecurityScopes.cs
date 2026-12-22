/* Copyright (C) 2022-present Jube Holdings Limited.
 *
 * This file is part of Jube™ software.

 * Jube™ is free software: you can redistribute it and/or modify it under the terms of the GNU Affero General Public License
 * as published by the Free Software Foundation, either version 3 of the License, or (at your option) any later version.
 * Jube™ is distributed in the hope that it will be useful, but WITHOUT ANY WARRANTY; without even the implied warranty
 * of MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE. See the GNU Affero General Public License for more details.

 * You should have received a copy of the GNU Affero General Public License along with Jube™. If not,
 * see <https://www.gnu.org/licenses/>.
 */

namespace Jube.Service.DynamicSql
{
    internal static class RowSecurityScopes
    {
        private const string User = "{{ESCAPED_USER}}";

        private static string NotDeleted(string alias)
        {
            return $"({alias}.\"Deleted\" = 0 OR {alias}.\"Deleted\" IS NULL)";
        }

        private static string InTenant(string tenantAlias)
        {
            return "EXISTS (SELECT 1 FROM \"UserInTenant\" uit WHERE uit.\"TenantRegistryId\" = " + tenantAlias +
                   ".\"Id\" AND uit.\"User\" = " + User + ")";
        }

        private static string RoleGrantedToUser(string roleTable, string foreignKey, string alias,
            string tenantAlias)
        {
            return $"EXISTS (SELECT 1 FROM \"{roleTable}\", \"RoleRegistry\", \"UserRegistry\" WHERE " +
                   $"\"{roleTable}\".\"{foreignKey}\" = {alias}.\"Guid\" AND " +
                   $"\"{roleTable}\".\"RoleRegistryGuid\" = \"RoleRegistry\".\"Guid\" AND " +
                   $"(\"{roleTable}\".\"Deleted\" = 0 OR \"{roleTable}\".\"Deleted\" IS NULL) AND " +
                   "\"RoleRegistry\".\"Guid\" = \"UserRegistry\".\"RoleRegistryGuid\" AND " +
                   $"\"RoleRegistry\".\"TenantRegistryId\" = {tenantAlias}.\"Id\" AND " +
                   "(\"RoleRegistry\".\"Deleted\" = 0 OR \"RoleRegistry\".\"Deleted\" IS NULL) AND " +
                   "\"UserRegistry\".\"Name\" = " + User + ")";
        }

        private static string OpenOrRoleGrantedToUser(string roleTable, string foreignKey, string alias,
            string tenantAlias)
        {
            return $"(NOT EXISTS (SELECT 1 FROM \"{roleTable}\" WHERE \"{roleTable}\".\"{foreignKey}\" = " +
                   $"{alias}.\"Guid\" AND (\"{roleTable}\".\"Deleted\" = 0 OR \"{roleTable}\".\"Deleted\" IS NULL)) OR " +
                   RoleGrantedToUser(roleTable, foreignKey, alias, tenantAlias) + ")";
        }

        private static string AnyOf(string scope)
        {
            return "ANY (ARRAY(" + scope + "))";
        }

        private static string ModelIds()
        {
            return "SELECT m.\"Id\" FROM \"EntityAnalysisModel\" m JOIN \"TenantRegistry\" mt ON mt.\"Id\" = " +
                   "m.\"TenantRegistryId\" AND " + NotDeleted("mt") + " WHERE " + NotDeleted("m") + " AND " +
                   InTenant("mt") + " AND " +
                   OpenOrRoleGrantedToUser("EntityAnalysisModelRole", "EntityAnalysisModelGuid", "m", "mt");
        }

        private static string TenantIds()
        {
            return "SELECT tr.\"Id\" FROM \"TenantRegistry\" tr WHERE " + NotDeleted("tr") + " AND " +
                   InTenant("tr");
        }

        private static string CaseWorkflowIds()
        {
            return "SELECT w.\"Id\" FROM \"CaseWorkflow\" w JOIN \"EntityAnalysisModel\" wm ON wm.\"Id\" = " +
                   "w.\"EntityAnalysisModelId\" AND " + NotDeleted("wm") + " JOIN \"TenantRegistry\" wt ON " +
                   "wt.\"Id\" = wm.\"TenantRegistryId\" AND " + NotDeleted("wt") + " WHERE " + NotDeleted("w") +
                   " AND " + InTenant("wt") + " AND " +
                   RoleGrantedToUser("CaseWorkflowRole", "CaseWorkflowGuid", "w", "wt");
        }

        private static string CaseWorkflowIdsInTheirOwnTenant()
        {
            return "SELECT w.\"Id\" FROM \"CaseWorkflow\" w JOIN \"TenantRegistry\" wt ON wt.\"Id\" = " +
                   "w.\"TenantRegistryId\" AND " + NotDeleted("wt") + " WHERE " + NotDeleted("w") + " AND " +
                   InTenant("wt") + " AND " + RoleGrantedToUser("CaseWorkflowRole", "CaseWorkflowGuid", "w", "wt");
        }

        private static string CaseWorkflowStatusIds()
        {
            return "SELECT s.\"Id\" FROM \"CaseWorkflowStatus\" s JOIN \"CaseWorkflow\" sw ON sw.\"Id\" = " +
                   "s.\"CaseWorkflowId\" JOIN \"EntityAnalysisModel\" sm ON sm.\"Id\" = sw.\"EntityAnalysisModelId\" AND " +
                   NotDeleted("sm") + " JOIN \"TenantRegistry\" st ON st.\"Id\" = sm.\"TenantRegistryId\" AND " +
                   NotDeleted("st") + " WHERE " + NotDeleted("s") + " AND " + InTenant("st") + " AND " +
                   RoleGrantedToUser("CaseWorkflowStatusRole", "CaseWorkflowStatusGuid", "s", "st");
        }

        private static string LiveVisualisationGrant(string alias, string tenantAlias)
        {
            return "EXISTS (SELECT 1 FROM \"VisualisationRegistryRole\" vg JOIN \"RoleRegistry\" vr ON vr.\"Guid\" = " +
                   "vg.\"RoleRegistryGuid\" AND vr.\"TenantRegistryId\" = " + tenantAlias + ".\"Id\" AND " +
                   "(vr.\"Deleted\" = 0 OR vr.\"Deleted\" IS NULL) WHERE vg.\"VisualisationRegistryGuid\" = " +
                   alias + ".\"Guid\" AND " + NotDeleted("vg") + ")";
        }

        private static string Landlord()
        {
            return "EXISTS (SELECT 1 FROM \"UserRegistry\" lu JOIN \"RoleRegistry\" lr ON lr.\"Guid\" = " +
                   "lu.\"RoleRegistryGuid\" AND lr.\"Active\" = 1 AND (lr.\"Deleted\" = 0 OR lr.\"Deleted\" IS NULL) " +
                   "JOIN \"TenantRegistry\" lt " +
                   "ON lt.\"Id\" = lr.\"TenantRegistryId\" AND lt.\"Active\" = 1 AND lt.\"Landlord\" = 1 WHERE " +
                   "lu.\"Active\" = 1 AND (lu.\"PasswordLocked\" = 0 OR lu.\"PasswordLocked\" IS NULL) AND " +
                   NotDeleted("lu") + " AND lu.\"Name\" = " + User + ")";
        }

        private static string VisualisationIds()
        {
            return "SELECT r.\"Id\" FROM \"VisualisationRegistry\" r JOIN \"TenantRegistry\" vt ON vt.\"Id\" = " +
                   "r.\"TenantRegistryId\" AND " + NotDeleted("vt") + " WHERE " + NotDeleted("r") + " AND " +
                   InTenant("vt") + " AND (" +
                   RoleGrantedToUser("VisualisationRegistryRole", "VisualisationRegistryGuid", "r", "vt") +
                   " OR (NOT " + LiveVisualisationGrant("r", "vt") + " AND " + Landlord() + "))";
        }

        private static string VisualisationDatasourceIds()
        {
            return "SELECT d.\"Id\" FROM \"VisualisationRegistryDatasource\" d WHERE " + NotDeleted("d") + " AND " +
                   "d.\"VisualisationRegistryId\" = " + AnyOf(VisualisationIds());
        }

        private static string VisualisationParameterIds()
        {
            return "SELECT p.\"Id\" FROM \"VisualisationRegistryParameter\" p WHERE " + NotDeleted("p") + " AND " +
                   "p.\"VisualisationRegistryId\" = " + AnyOf(VisualisationIds());
        }

        internal static string ModelOwned(string from, string alias, string column, string extra = "")
        {
            return from + "WHERE " + alias + ".\"" + column + "\" = " + AnyOf(ModelIds()) + extra;
        }

        internal static string ModelOwnedByGuid(string from, string modelAlias, string parentAlias, string column,
            string extra = "")
        {
            return from + "JOIN \"EntityAnalysisModel\" " + modelAlias + " ON " + modelAlias + ".\"Guid\" = " +
                   parentAlias + ".\"" + column + "\" AND " + NotDeleted(modelAlias) + " AND " + modelAlias +
                   ".\"Id\" = " + AnyOf(ModelIds()) + (extra.Length > 0 ? " WHERE " + extra[5..] : "");
        }

        internal static string TenantOwned(string from, string alias, string extra = "")
        {
            return from + "WHERE " + alias + ".\"TenantRegistryId\" = " + AnyOf(TenantIds()) + extra;
        }

        internal static string CaseWorkflowJoins(string from, string caseAlias, int firstAlias)
        {
            var workflow = "t" + firstAlias;
            var status = "t" + (firstAlias + 1);

            return from + "JOIN \"CaseWorkflow\" " + workflow + " ON " + workflow + ".\"Guid\" = " + caseAlias +
                   ".\"CaseWorkflowGuid\" AND " + NotDeleted(workflow) + " AND " + workflow + ".\"Id\" = " +
                   AnyOf(CaseWorkflowIds()) + " JOIN \"CaseWorkflowStatus\" " + status + " ON " + status +
                   ".\"Guid\" = " + caseAlias + ".\"CaseWorkflowStatusGuid\" AND " + status +
                   ".\"CaseWorkflowId\" = " + workflow + ".\"Id\" AND " + NotDeleted(status) + " AND " + status +
                   ".\"Id\" = " + AnyOf(CaseWorkflowStatusIds());
        }

        internal static string CaseWorkflowOwned(string from, string workflowAlias, string column)
        {
            return from + "JOIN \"CaseWorkflow\" " + workflowAlias + " ON " + workflowAlias + ".\"Guid\" = " +
                   "t0.\"" + column + "\" AND " + NotDeleted(workflowAlias) + " AND " + workflowAlias + ".\"Id\" = " +
                   AnyOf(CaseWorkflowIdsInTheirOwnTenant());
        }

        internal static string TenantMemberOwned(string from, string column)
        {
            return from + "WHERE t0.\"" + column + "\" = " +
                   AnyOf("SELECT uit.\"TenantRegistryId\" FROM \"UserInTenant\" uit WHERE uit.\"User\" = " + User);
        }

        internal static string VisualisationVisible(string alias)
        {
            return alias + ".\"Id\" = " + AnyOf(VisualisationIds());
        }

        internal static string VisualisationDatasourceOwned(string from, string column)
        {
            return from + "WHERE t0.\"" + column + "\" = " + AnyOf(VisualisationDatasourceIds());
        }

        internal static string VisualisationParameterOwned(string from, string column)
        {
            return from + "WHERE t0.\"" + column + "\" = " + AnyOf(VisualisationParameterIds());
        }
    }
}