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

using Jube.Service.Agent.Models;
using System.ComponentModel;
using System.Globalization;
using FluentValidation.Results;
using Jube.Data.Context;
using Jube.Data.Repository;
using Jube.Data.Repository.Models;
using Jube.Dto.Repository.WorkingCalendar;
using Jube.Resources;
using Jube.Service.Exceptions.Repository.Process;
using Jube.Service.Observability;
using Jube.Service.Process.Calendar;
using Jube.Service.Reactivity.Interfaces;
using Jube.Service.Security;
using log4net;
using Microsoft.Extensions.Localization;

namespace Jube.Service.Repository.WorkingCalendar
{
    public sealed class WorkingCalendarService
    {
        public const int AdministerPermission = 85;
        public const int MaximumDays = 28;
        public const int MaximumHolidays = 500;
        public const int MaximumNameCharacters = 200;

        private static readonly int[] administerPermissions = [AdministerPermission];

        private readonly ILog auditLog;
        private readonly DbContext dbContext;
        private readonly ILog log;
        private readonly PermissionValidation permissionValidation;
        private readonly IServiceChangeBus serviceChangeBus;
        private readonly IStringLocalizer strings;
        private readonly int tenantRegistryId;
        private readonly string userName;

        private WorkingCalendarService(DbContext dbContext, string userName, int tenantRegistryId,
            PermissionValidation permissionValidation, ILog log, ILog auditLog, IServiceChangeBus serviceChangeBus,
            IStringLocalizer strings)
        {
            this.dbContext = dbContext;
            this.userName = userName;
            this.tenantRegistryId = tenantRegistryId;
            this.permissionValidation = permissionValidation;
            this.log = log;
            this.auditLog = auditLog;
            this.serviceChangeBus = serviceChangeBus;
            this.strings = strings;
        }

        public static IReadOnlyList<int> RequiredPermissions => administerPermissions;

        public static Task<WorkingCalendarService> CreateAsync(DbContext dbContext, string? userName, ILog log,
            IStringLocalizerFactory stringLocalizerFactory, IServiceChangeBus serviceChangeBus,
            CancellationToken token = default)
        {
            return CreateAsync(dbContext, userName, log, stringLocalizerFactory, serviceChangeBus,
                LogManager.GetLogger("Jube.Audit"), token);
        }

        internal static async Task<WorkingCalendarService> CreateAsync(DbContext dbContext, string? userName, ILog log,
            IStringLocalizerFactory stringLocalizerFactory, IServiceChangeBus serviceChangeBus, ILog auditLog,
            CancellationToken token = default)
        {
            var strings = stringLocalizerFactory.Create(typeof(WorkingCalendarResources));

            if (string.IsNullOrWhiteSpace(userName))
            {
                if (log.IsWarnEnabled)
                {
                    log.Warn("WorkingCalendar.Create: no authenticated user; refusing.");
                }

                throw new NotAuthenticatedException(strings[WorkingCalendarResources.NotAuthenticated]);
            }

            var resolvedTenantRegistryId = await UserInTenantRepository
                .GetTenantRegistryIdAsync(dbContext, userName, token).ConfigureAwait(false);

            if (resolvedTenantRegistryId is null)
            {
                if (log.IsWarnEnabled)
                {
                    log.Warn($"WorkingCalendar.Create: user '{userName}' resolves to no tenant; refusing.");
                }

                throw new NotAuthenticatedException(strings[WorkingCalendarResources.NotAuthenticated]);
            }

            var permissionValidation = await PermissionValidation.CreateAsync(dbContext, userName, log, token)
                .ConfigureAwait(false);

            return new WorkingCalendarService(dbContext, userName, resolvedTenantRegistryId.Value, permissionValidation,
                log, auditLog,
                serviceChangeBus, strings);
        }

        public static string Format(int minute)
        {
            return $"{minute / 60:00}:{minute % 60:00}";
        }

        public static bool TryParseTime(string? text, out int minute)
        {
            minute = 0;

            if (text is not [_, _, ':', _, _]
                || !int.TryParse(text.AsSpan(0, 2), NumberStyles.None, CultureInfo.InvariantCulture, out var hours)
                || !int.TryParse(text.AsSpan(3, 2), NumberStyles.None, CultureInfo.InvariantCulture, out var minutes)
                || minutes > 59 || hours > 24 || (hours == 24 && minutes != 0))
            {
                return false;
            }

            minute = hours * 60 + minutes;

            return true;
        }

        [Description("Returns the working calendar the tenant's process deadlines are counted in: its time " +
                     "zone, working periods for each weekday and holidays. Says when it is the built-in Monday " +
                     "to Friday 09:00 to 17:00 UTC default because none was saved.")]
        [ServiceOperation("WorkingCalendarGet", OperationKind.Read, Idempotent = true)]
        public async Task<WorkingCalendarDto> GetAsync(CancellationToken token = default)
        {
            using var op = OperationScope.Start("WorkingCalendar", "Get", userName, tenantRegistryId, auditLog, log,
                serviceChangeBus);

            try
            {
                EnsurePermitted("WorkingCalendar.Get");

                var rows = await new WorkingCalendarRepository(dbContext, tenantRegistryId, userName).GetAsync(token)
                    .ConfigureAwait(false);

                if (rows is null)
                {
                    return new WorkingCalendarDto
                    {
                        TimeZoneId = BusinessCalendar.DefaultTimeZoneId,
                        IsDefault = true,
                        Days =
                        [
                            .. BusinessCalendar.Default.Intervals.OrderBy(i => i.Day).Select(i =>
                                new WorkingCalendarDayDto
                                {
                                    DayOfWeek = (int)i.Day,
                                    Start = Format(i.StartMinute),
                                    End = Format(i.EndMinute)
                                })
                        ]
                    };
                }

                return ToDto(rows);
            }
            catch (ForbiddenException)
            {
                op.Outcome("forbidden");
                throw;
            }
            catch (DtoValidationException)
            {
                op.Outcome("invalid");
                throw;
            }
            catch (NotFoundException)
            {
                op.Outcome("not_found");
                throw;
            }
            catch (ConflictException)
            {
                op.Outcome("conflict");
                throw;
            }
            catch (OperationCanceledException)
            {
                op.Outcome("cancelled");
                throw;
            }
            catch (Exception ex)
            {
                op.Error(ex);
                log.Error($"WorkingCalendar.Get: unexpected failure user={userName}", ex);
                throw;
            }
        }

        [Description("Replaces the tenant's working calendar with the time zone, working periods and holidays " +
                     "given. Repeating the same calendar changes nothing more.")]
        [ServiceOperation("WorkingCalendarReplace", OperationKind.Write, Idempotent = true)]
        public async Task<WorkingCalendarDto> ReplaceAsync(
            [Description(
                "The calendar: an IANA time zone name, the working periods for each weekday and the holidays as whole days.")]
            WorkingCalendarDto? request,
            CancellationToken token = default)
        {
            using var op = OperationScope.Start("WorkingCalendar", "Replace", userName, tenantRegistryId, auditLog, log,
                serviceChangeBus);

            try
            {
                EnsurePermitted("WorkingCalendar.Replace");

                if (request is null)
                {
                    throw Invalid("Request", WorkingCalendarResources.CalendarRequired, "CalendarNotEmpty");
                }

                var zone = WorkingCalendarLoader.Zone(request.TimeZoneId)
                           ?? throw Invalid("TimeZone", WorkingCalendarResources.TimeZoneInvalid, "TimeZoneInvalid");

                var days = ValidateDays(request.Days ?? []);
                var holidays = ValidateHolidays(request.Holidays ?? []);

                var rows = await new WorkingCalendarRepository(dbContext, tenantRegistryId, userName)
                    .ReplaceAsync(zone.Id, days, holidays, token).ConfigureAwait(false);

                return ToDto(rows);
            }
            catch (ForbiddenException)
            {
                op.Outcome("forbidden");
                throw;
            }
            catch (DtoValidationException)
            {
                op.Outcome("invalid");
                throw;
            }
            catch (NotFoundException)
            {
                op.Outcome("not_found");
                throw;
            }
            catch (ConflictException)
            {
                op.Outcome("conflict");
                throw;
            }
            catch (OperationCanceledException)
            {
                op.Outcome("cancelled");
                throw;
            }
            catch (Exception ex)
            {
                op.Error(ex);
                log.Error($"WorkingCalendar.Replace: unexpected failure user={userName}", ex);
                throw;
            }
        }

        private List<(short, short, short)> ValidateDays(List<WorkingCalendarDayDto> requested)
        {
            switch (requested.Count)
            {
                case 0:
                    throw Invalid("Days", WorkingCalendarResources.DaysRequired, "DaysNotEmpty");
                case > MaximumDays:
                    throw Invalid("Days", WorkingCalendarResources.DaysMaxCount, "DaysMaximumCount", MaximumDays);
            }

            var result = new List<(short Day, short Start, short End)>();

            foreach (var day in requested)
            {
                if (day.DayOfWeek is < 0 or > 6)
                {
                    throw Invalid("Days", WorkingCalendarResources.WeekdayInvalid, "WeekdayInvalid");
                }

                if (!TryParseTime(day.Start, out var start) || !TryParseTime(day.End, out var end) || start >= 1440
                    || end <= start)
                {
                    throw Invalid("Days", WorkingCalendarResources.PeriodInvalid, "PeriodInvalid");
                }

                result.Add(((short)day.DayOfWeek, (short)start, (short)end));
            }

            foreach (var group in result.GroupBy(r => r.Day))
            {
                var ordered = group.OrderBy(g => g.Start).ToList();

                for (var i = 1; i < ordered.Count; i++)
                {
                    if (ordered[i].Start < ordered[i - 1].End)
                    {
                        throw Invalid("Days", WorkingCalendarResources.PeriodsOverlap, "PeriodsOverlap");
                    }
                }
            }

            return [.. result.Select(r => (r.Day, r.Start, r.End))];
        }

        private List<(DateTime, string)> ValidateHolidays(List<WorkingCalendarHolidayDto> requested)
        {
            if (requested.Count > MaximumHolidays)
            {
                throw Invalid("Holidays", WorkingCalendarResources.HolidaysMaxCount, "HolidaysMaximumCount",
                    MaximumHolidays);
            }

            var result = new List<(DateTime Date, string Name)>();

            foreach (var holiday in requested)
            {
                if (!DateTime.TryParseExact(holiday.Date, "yyyy-MM-dd", CultureInfo.InvariantCulture,
                        DateTimeStyles.None, out var date))
                {
                    throw Invalid("Holidays", WorkingCalendarResources.HolidayDateInvalid, "HolidayDateInvalid");
                }

                var name = holiday.Name?.Trim() ?? string.Empty;

                if (name.Length is 0 or > MaximumNameCharacters)
                {
                    throw Invalid("Holidays", WorkingCalendarResources.HolidayNameLength, "HolidayNameLength",
                        MaximumNameCharacters);
                }

                if (result.Any(r => r.Date == date))
                {
                    throw Invalid("Holidays", WorkingCalendarResources.HolidayDuplicate, "HolidayDuplicate");
                }

                result.Add((date, name));
            }

            return [.. result.OrderBy(r => r.Date).Select(r => (r.Date, r.Name))];
        }

        private static WorkingCalendarDto ToDto(WorkingCalendarRows rows)
        {
            return new WorkingCalendarDto
            {
                TimeZoneId = rows.Calendar.TimeZoneId,
                IsDefault = false,
                Days =
                [
                    .. rows.Days.Select(d => new WorkingCalendarDayDto
                    {
                        DayOfWeek = d.DayOfWeekId,
                        Start = Format(d.StartMinute),
                        End = Format(d.EndMinute)
                    })
                ],
                Holidays =
                [
                    .. rows.Holidays.Select(h => new WorkingCalendarHolidayDto
                    {
                        Date = h.HolidayDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
                        Name = h.Name
                    })
                ]
            };
        }

        private void EnsurePermitted(string op)
        {
            if (permissionValidation.ActiveUser && permissionValidation.Validate(administerPermissions))
            {
                return;
            }

            if (log.IsWarnEnabled)
            {
                log.Warn($"{op}: permission denied user={userName} specs=[{string.Join(",", administerPermissions)}]");
            }

            throw new ForbiddenException(strings[WorkingCalendarResources.PermissionDenied], administerPermissions);
        }

        private DtoValidationException Invalid(string propertyName, string resourceKey, string errorCode,
            params object[] arguments)
        {
            if (log.IsWarnEnabled)
            {
                log.Warn($"WorkingCalendar: validation failed user={userName} props=[{propertyName}] code={errorCode}");
            }

            return new DtoValidationException(new ValidationResult(
            [
                new ValidationFailure(propertyName, string.Format(strings[resourceKey], arguments))
                {
                    ErrorCode = errorCode
                }
            ]));
        }
    }
}