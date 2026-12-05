using Dapper;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DMS.BLL.Services
{
    public class DatabaseCreatorService
    {
        private readonly IConfiguration _configuration;

        public DatabaseCreatorService(IConfiguration configuration)
        {
            _configuration = configuration;
        }

//        public async Task CreateDatabaseAsync(string databaseName)
//        {
//            var connectionString =
//                _configuration.GetConnectionString("MasterConnection");

//            using var connection =
//                new SqlConnection(connectionString);

//            await connection.OpenAsync();

//            var sql = $@"
//IF NOT EXISTS
//(
//    SELECT *
//    FROM sys.databases
//    WHERE name = '{databaseName}'
//)
//BEGIN
//    CREATE DATABASE [{databaseName}]
//END
//";

//            await connection.ExecuteAsync(sql);
//        }

        public async Task CreateDatabaseAsync(string databaseName)
        {
            var connectionString =
                _configuration.GetConnectionString("MasterConnection");

            await using var connection =
                new SqlConnection(connectionString);

            await connection.OpenAsync();

            var safeDatabaseName =
                databaseName.Replace("]", "]]");

            var sql = $@"
IF DB_ID(N'{safeDatabaseName}') IS NULL
BEGIN
    CREATE DATABASE [{safeDatabaseName}]
END";

            await using var command =
                new SqlCommand(sql, connection);

            await command.ExecuteNonQueryAsync();
        }


        public async Task CloneDatabaseAsync(
            string templateDatabaseName,
            string newDatabaseName)
        {
            var connectionString =
                _configuration.GetConnectionString("MasterConnection");

            await using var connection =
                new SqlConnection(connectionString);

            await connection.OpenAsync();

            if (string.Equals(
                templateDatabaseName,
                newDatabaseName,
                StringComparison.OrdinalIgnoreCase))
            {
                throw new Exception(
                    "Template database and new database cannot be the same.");
            }

            // ==========================================
            // 1. Check Template Database
            // ==========================================

            var checkTemplateSql = @"
SELECT DB_ID(@DatabaseName);";

            await using (var command =
                new SqlCommand(checkTemplateSql, connection))
            {
                command.Parameters.AddWithValue(
                    "@DatabaseName",
                    templateDatabaseName);

                var result = await command.ExecuteScalarAsync();

                if (result == null || result == DBNull.Value)
                {
                    throw new Exception(
                        $"Template database '{templateDatabaseName}' was not found.");
                }
            }


            // ==========================================
            // 2. Check New Database
            // ==========================================

            var checkNewDbSql = @"
SELECT DB_ID(@DatabaseName);";

            await using (var command =
                new SqlCommand(checkNewDbSql, connection))
            {
                command.Parameters.AddWithValue(
                    "@DatabaseName",
                    newDatabaseName);

                var result = await command.ExecuteScalarAsync();

                if (result != null &&
                    result != DBNull.Value)
                {
                    throw new Exception(
                        $"Database '{newDatabaseName}' already exists.");
                }
            }


            // ==========================================
            // 3. Get Backup Path
            // ==========================================

            var backupFolder =
                _configuration["VaultTemplate:BackupPath"];

            if (string.IsNullOrWhiteSpace(backupFolder))
            {
                throw new Exception(
                    "VaultTemplate:BackupPath is not configured.");
            }

            Directory.CreateDirectory(backupFolder);

            var backupFile =
                Path.Combine(
                    backupFolder,
                    $"{newDatabaseName}_{DateTime.Now:yyyyMMddHHmmss}.bak");


            // ==========================================
            // 4. Backup Template
            // ==========================================

            var safeTemplateName =
                templateDatabaseName.Replace("]", "]]");

            var safeBackupFile =
                backupFile.Replace("'", "''");

            var backupSql = $@"
BACKUP DATABASE [{safeTemplateName}]
TO DISK = N'{safeBackupFile}'
WITH COPY_ONLY,
     INIT,
     FORMAT,
     STATS = 10;";

            await using (var command =
                new SqlCommand(backupSql, connection))
            {
                command.CommandTimeout = 0;

                await command.ExecuteNonQueryAsync();
            }


            // ==========================================
            // 5. Read Logical File Names
            // ==========================================

            string logicalDataName = null;
            string logicalLogName = null;

            var fileListSql = $@"
RESTORE FILELISTONLY
FROM DISK = N'{safeBackupFile}';";

            await using (var command =
                new SqlCommand(fileListSql, connection))
            {
                command.CommandTimeout = 0;

                await using var reader =
                    await command.ExecuteReaderAsync();

                while (await reader.ReadAsync())
                {
                    var logicalName =
                        reader["LogicalName"].ToString();

                    var type =
                        reader["Type"].ToString();

                    if (type == "D" &&
                        logicalDataName == null)
                    {
                        logicalDataName = logicalName;
                    }

                    if (type == "L" &&
                        logicalLogName == null)
                    {
                        logicalLogName = logicalName;
                    }
                }
            }

            if (string.IsNullOrWhiteSpace(logicalDataName))
            {
                throw new Exception(
                    "Data file was not found in template database.");
            }

            if (string.IsNullOrWhiteSpace(logicalLogName))
            {
                throw new Exception(
                    "Log file was not found in template database.");
            }


            // ==========================================
            // 6. Get SQL Server Default Paths
            // ==========================================

            string dataPath;
            string logPath;

            var pathSql = @"
SELECT
    CAST(SERVERPROPERTY('InstanceDefaultDataPath') AS NVARCHAR(4000)),
    CAST(SERVERPROPERTY('InstanceDefaultLogPath') AS NVARCHAR(4000));";

            await using (var command =
                new SqlCommand(pathSql, connection))
            {
                await using var reader =
                    await command.ExecuteReaderAsync();

                if (!await reader.ReadAsync())
                {
                    throw new Exception(
                        "Could not determine SQL Server default paths.");
                }

                dataPath = reader.IsDBNull(0)
                    ? null
                    : reader.GetString(0);

                logPath = reader.IsDBNull(1)
                    ? null
                    : reader.GetString(1);
            }

            if (string.IsNullOrWhiteSpace(dataPath))
            {
                throw new Exception(
                    "SQL Server data path could not be determined.");
            }

            if (string.IsNullOrWhiteSpace(logPath))
            {
                logPath = dataPath;
            }


            // ==========================================
            // 7. Target MDF / LDF
            // ==========================================

            var newDataFile =
                Path.Combine(
                    dataPath,
                    $"{newDatabaseName}.mdf");

            var newLogFile =
                Path.Combine(
                    logPath,
                    $"{newDatabaseName}_log.ldf");


            // ==========================================
            // 8. Restore Database
            // ==========================================

            var safeNewDatabaseName =
                newDatabaseName.Replace("]", "]]");

            var safeLogicalDataName =
                logicalDataName.Replace("'", "''");

            var safeLogicalLogName =
                logicalLogName.Replace("'", "''");

            var safeNewDataFile =
                newDataFile.Replace("'", "''");

            var safeNewLogFile =
                newLogFile.Replace("'", "''");

            var restoreSql = $@"
RESTORE DATABASE [{safeNewDatabaseName}]
FROM DISK = N'{safeBackupFile}'
WITH
    MOVE N'{safeLogicalDataName}'
        TO N'{safeNewDataFile}',

    MOVE N'{safeLogicalLogName}'
        TO N'{safeNewLogFile}',

    RECOVERY,
    STATS = 10;";

            await using (var command =
                new SqlCommand(restoreSql, connection))
            {
                command.CommandTimeout = 0;

                await command.ExecuteNonQueryAsync();
            }
        }
    }
}
