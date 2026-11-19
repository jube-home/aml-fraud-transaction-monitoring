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

using System.Globalization;
using Jube.Data.Context;
using Jube.Data.Repository;
using Jube.Data.Repository.Models;
using Jube.Dto.Repository.WorkingCalendar;
using Jube.Service.Exceptions.Repository.ProcessDefinition;
using Jube.Service.Process.Calendar;
using Jube.Service.Security;
using log4net;

namespace Jube.Service.Repository.WorkingCalendar
{
    public sealed class WorkingCalendarService
    {
        public const int AdministerPermission = 85;
        public const int MaximumDays = 28;
        public const int MaximumHolidays = 500;
        public const int MaximumNameCharacters = 200;

        private static readonly int[] administerPermissions = [AdministerPermission];

        private readonly DbContext dbContext;
        private readonly PermissionValidation permissionValidation;
        private readonly int tenantRegistryId;
        private readonly string userName;

        private WorkingCalendarService(DbContext dbContext, string userName, int tenantRegistryId,
            PermissionValidation permissionValidation)
        {
            this.dbContext = dbContext;
            this.userName = userName;
            this.tenantRegistryId = tenantRegistryId;
            this.permissionValidation = permissionValidation;
        }

        public static IReadOnlyList<int> RequiredPermissions => administerPermissions;

        public static async Task<WorkingCalendarService> CreateAsync(
            DbContext dbContext, string? userName, ILog log, CancellationToken token = default)
        {
            if (string.IsNullOrWhiteSpace(userName))
            {
                throw new NotAuthenticatedException("The request is not authenticated.");
            }

            var tenant = await UserInTenantRepository.GetTenantRegistryIdAsync(dbContext, userName, token)
                .ConfigureAwait(false) ?? throw new NotAuthenticatedException("The request is not authenticated.");

            return new WorkingCalendarService(dbContext, userName, tenant,
                await PermissionValidation.CreateAsync(dbContext, userName, log, token).ConfigureAwait(false));
        }

        public static string Format(int minute)
        {
            return $"{minute / 60:00}:{minute % 60:00}";
        }

        public static bool TryParseTime(string? text, out int minute)
        {
            minute = 0;

            if (text is null || text.Length != 5 || text[2] != ':'
                || !int.TryParse(text.AsSpan(0, 2), NumberStyles.None, CultureInfo.InvariantCulture, out var hours)
                || !int.TryParse(text.AsSpan(3, 2), NumberStyles.None, CultureInfo.InvariantCulture, out var minutes)
                || minutes > 59 || hours > 24 || (hours == 24 && minutes != 0))
            {
                return false;
            }

            minute = (hours * 60) + minutes;

            return true;
        }

        public async Task<WorkingCalendarDto> GetAsync(CancellationToken token = default)
        {
            Require("The permission needed to see the working calendar is not held.");

            var rows = await new WorkingCalendarRepository(dbContext, tenantRegistryId, userName).GetAsync(token)
                .ConfigureAwait(false);

            if (rows is null)
            {
                return new WorkingCalendarDto
                {
                    TimeZoneId = BusinessCalendar.DefaultTimeZoneId,
                    IsDefault = true,
                    Days = [.. BusinessCalendar.Default.Intervals.OrderBy(i => i.Day).Select(i => new WorkingCalendarDayDto
                    {
                        DayOfWeek = (int)i.Day,
                        Start = Format(i.StartMinute),
                        End = Format(i.EndMinute)
                    })]
                };
            }

            return ToDto(rows);
        }

        public async Task<WorkingCalendarDto> ReplaceAsync(WorkingCalendarDto? request, CancellationToken token = default)
        {
            Require("The permission needed to change the working calendar is not held.");

            if (request is null)
            {
                throw new ValidationException("A working calendar is required.");
            }

            var zone = WorkingCalendarLoader.Zone(request.TimeZoneId)
                       ?? throw new ValidationException("The time zone is not one this server knows. Use an IANA name such as Europe/London.");

            var days = ValidateDays(request.Days ?? []);
            var holidays = ValidateHolidays(request.Holidays ?? []);

            var rows = await new WorkingCalendarRepository(dbContext, tenantRegistryId, userName)
                .ReplaceAsync(zone.Id, days, holidays, token).ConfigureAwait(false);

            return ToDto(rows);
        }

        private static List<(short, short, short)> ValidateDays(List<WorkingCalendarDayDto> requested)
        {
            if (requested.Count == 0)
            {
                throw new ValidationException("At least one working period is needed, or nothing could ever fall due.");
            }

            if (requested.Count > MaximumDays)
            {
                throw new ValidationException($"At most {MaximumDays} working periods can be saved.");
            }

            var result = new List<(short Day, short Start, short End)>();

            foreach (var day in requested)
            {
                if (day.DayOfWeek is < 0 or > 6)
                {
                    throw new ValidationException("The weekday must be 0 (Sunday) to 6 (Saturday).");
                }

                if (!TryParseTime(day.Start, out var start) || !TryParseTime(day.End, out var end) || start >= 1440
                    || end <= start)
                {
                    throw new ValidationException(
                        "Each working period needs a start and an end as HH:mm, with the end after the start.");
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
                        throw new ValidationException("Working periods on the same weekday cannot overlap.");
                    }
                }
            }

            return [.. result.Select(r => (r.Day, r.Start, r.End))];
        }

        private static List<(DateTime, string)> ValidateHolidays(List<WorkingCalendarHolidayDto> requested)
        {
            if (requested.Count > MaximumHolidays)
            {
                throw new ValidationException($"At most {MaximumHolidays} holidays can be saved.");
            }

            var result = new List<(DateTime Date, string Name)>();

            foreach (var holiday in requested)
            {
                if (!DateTime.TryParseExact(holiday.Date, "yyyy-MM-dd", CultureInfo.InvariantCulture,
                        DateTimeStyles.None, out var date))
                {
                    throw new ValidationException("Each holiday needs a date as yyyy-MM-dd.");
                }

                var name = holiday.Name?.Trim() ?? string.Empty;

                if (name.Length is 0 or > MaximumNameCharacters)
                {
                    throw new ValidationException($"Each holiday needs a name of 1 to {MaximumNameCharacters} characters.");
                }

                if (result.Any(r => r.Date == date))
                {
                    throw new ValidationException("A date can be a holiday only once.");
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
                Days = [.. rows.Days.Select(d => new WorkingCalendarDayDto
                {
                    DayOfWeek = d.DayOfWeekId,
                    Start = Format(d.StartMinute),
                    End = Format(d.EndMinute)
                })],
                Holidays = [.. rows.Holidays.Select(h => new WorkingCalendarHolidayDto
                {
                    Date = h.HolidayDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
                    Name = h.Name
                })]
            };
        }

        private void Require(string message)
        {
            if (!permissionValidation.ActiveUser || !permissionValidation.Validate(administerPermissions))
            {
                throw new ForbiddenException(message, administerPermissions);
            }
        }
    }
}
