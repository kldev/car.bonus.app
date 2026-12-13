namespace Calculations.Api.Common;

/// <summary>
/// Every route of the API as a constant: the endpoints map them, the tests and Location headers build addresses with
/// the <c>...Of</c> methods. The same paths as the Quarkus backend - the frontend calls both.
/// </summary>
public static class ApiEndpoints
{
    private const string Base = "/api";

    /// <summary>The OpenAPI document - the default pattern of MapOpenApi, /openapi/{documentName}.json.</summary>
    public const string OpenApiV1 = "/openapi/v1.json";

    public static class Health
    {
        /// <summary>The process runs (no checks).</summary>
        public const string Live = "/health/live";

        /// <summary>Takes requests: the database answers. The Docker HEALTHCHECK asks this one.</summary>
        public const string Ready = "/health/ready";
    }

    /// <summary>{month} is "2026-11" or any day of the month, "2026-11-15".</summary>
    public static class CarBonus
    {
        public const string Month = Base + "/car-bonus/{month}";
        public const string Calculate = Month + "/calculate";
        public const string Preview = Month + "/preview";
        public const string Days = Month + "/employees/{employeeId:int}/days";

        public static string MonthOf(string month) => $"{Base}/car-bonus/{month}";

        public static string CalculateOf(string month) => $"{MonthOf(month)}/calculate";

        public static string PreviewOf(string month) => $"{MonthOf(month)}/preview";

        public static string DaysOf(string month, int employeeId) => $"{MonthOf(month)}/employees/{employeeId}/days";
    }

    public static class PayrollMonths
    {
        public const string List = Base + "/payroll-months";
        public const string Close = List + "/{month}/close";
        public const string Reopen = List + "/{month}/reopen";
        public const string Log = List + "/{month}/log";

        public static string CloseOf(string month) => $"{List}/{month}/close";

        public static string ReopenOf(string month) => $"{List}/{month}/reopen";

        public static string LogOf(string month) => $"{List}/{month}/log";
    }

    public static class Employees
    {
        public const string List = Base + "/employees";
        public const string Create = Base + "/employees";

        /// <summary>One employee: GET reads, PUT renames, DELETE removes.</summary>
        public const string ById = Base + "/employees/{id:int}";

        public static string Of(int id) => $"{List}/{id}";
    }

    public static class Projects
    {
        public const string List = Base + "/projects";
        public const string Create = Base + "/projects";

        /// <summary>One project by its code, in any case (prj-a = PRJ-A).</summary>
        public const string ByCode = Base + "/projects/{code}";

        public static string Of(string code) => $"{List}/{Uri.EscapeDataString(code)}";
    }

    public static class Assignments
    {
        /// <summary>Optional filters: ?employeeId=2&amp;projectCode=PRJ-B.</summary>
        public const string List = Base + "/assignments";

        public const string Create = Base + "/assignments";
        public const string ById = Base + "/assignments/{id:int}";

        public static string Of(int id) => $"{List}/{id}";
    }

    /// <summary>Car status changes "from a day" of one employee; {effectiveFrom} is "2026-11-16".</summary>
    public static class CarStatus
    {
        public const string Periods = Base + "/employees/{employeeId:int}/car-status";
        public const string Change = Periods + "/{effectiveFrom}";

        public static string PeriodsOf(int employeeId) => $"{Base}/employees/{employeeId}/car-status";

        public static string ChangeOf(int employeeId, string effectiveFrom) => $"{PeriodsOf(employeeId)}/{effectiveFrom}";
    }
}
