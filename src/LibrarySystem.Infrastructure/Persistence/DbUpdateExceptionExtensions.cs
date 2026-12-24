using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace LibrarySystem.Infrastructure.Persistence;

internal static class DbUpdateExceptionExtensions
{
    // 2601 and 2627 are SQL Server's error numbers for a duplicate value.
    public static bool IsDuplicateKey(this DbUpdateException ex) =>
        ex.InnerException is SqlException { Number: 2601 or 2627 };
}
