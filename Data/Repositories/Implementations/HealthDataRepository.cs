using Microsoft.Data.SqlClient;
using System.Data;
using System.Globalization;
using WEBABDMM2API.Data.Interfaces;
using WEBABDMM2API.Data.Repositories.Interfaces;
using WEBABDMM2API.Models.Entities;

namespace WEBABDMM2API.Data.Repositories.Implementations
{
    public class HealthDataRepository: IHealthDataRepository
    {
        private readonly PatientDbConnectionFactory _patientConnectionFactory;
        private readonly ILogger<HealthDataRepository> _logger;

        public HealthDataRepository(
        PatientDbConnectionFactory patientConnectionFactory,
        ILogger<HealthDataRepository> logger)
        {
            _patientConnectionFactory = patientConnectionFactory;
            _logger = logger;
        }
        
        public async Task<PatientEntity> GetPatinetDetailsRepoDetails(string abhaAddress)
        {
            const string query = @"
                 SELECT * FROM  MSTPATINDX WHERE ABHAADDRESS = @abhaAddress
            ";

            using var connection = _patientConnectionFactory.CreateConnection();

            using var command = connection.CreateCommand();

            command.CommandText = query;

            AddParameter(command,"@abhaAddress", DbType.String, abhaAddress);

            // Open connection asynchronously
            if (connection is SqlConnection sqlConnection)
            {
                await sqlConnection.OpenAsync();
            }
            else
            {
                connection.Open();
            }

            using var reader = await ExecuteReaderAsync(command);

            if (reader.Read())
            {
                return MapToPatientEntity(reader);
            }

            return null;
        }

        // Other Types Function Will be added here based on the requirement
            

        // Get Labrotory data  
        public async Task<List<DiagnosticReportEntity>> GetDiagnosticLabReportsRepoAsync(
            string mrNo,
            DateTime fromDate,
            DateTime toDate)
            {

            const string query = @"
                    SELECT DISTINCT
                        h.RESULTNO,
                        t.TESTNAME,
                        h.RESULTDATE,
                        h.RESULTTIME,
                        h.REMARKS,
                        h.LABTYPE,
                        h.MRNO
                    FROM LABRESULTHD h
                    INNER JOIN LABRESULTDT d
                        ON h.RESULTNO = d.RESULTNO
                    INNER JOIN LABTESTMAST t
                        ON t.TESTCODE = d.TESTCODE
                    WHERE
                        h.MRNO = @mrNo
                        AND h.RESULTDATE BETWEEN @fromDate AND @toDate
                ";

            using var connection = _patientConnectionFactory.CreateConnection();

            using var command = connection.CreateCommand();

            command.CommandText = query;

            AddParameter(
                command,
                "@mrNo",
                DbType.String,
                mrNo);

            AddParameter(
                command,
                "@fromDate",
                DbType.String,
                fromDate.ToString("yyyyMMdd"));

            AddParameter(
                command,
                "@toDate",
                DbType.String,
                toDate.ToString("yyyyMMdd"));

            // Open connection asynchronously
            if (connection is SqlConnection sqlConnection)
            {
                await sqlConnection.OpenAsync();
            }
            else
            {
                connection.Open();
            }

            using var reader = await ExecuteReaderAsync(command);

            var reports = new List<DiagnosticReportEntity>();

            while (reader.Read())
            {
                reports.Add(MapToDiagnosticReportEntity(reader));
            }

            return reports;
        }


        private static DiagnosticReportEntity MapToDiagnosticReportEntity(IDataReader reader)
        {
            return new DiagnosticReportEntity
            {
                ReportId =
                    reader["RESULTNO"]?.ToString()
                    ?? string.Empty,

                PatientId =
                    reader["MRNO"]?.ToString()
                    ?? string.Empty,

                TestName =
                    reader["TESTNAME"]?.ToString()
                    ?? string.Empty,

                Conclusion =
                    reader["REMARKS"]?.ToString(),

                IssuedAtUtc =
                    BuildReportDateTime(
                        reader["RESULTDATE"]?.ToString(),
                        reader["RESULTTIME"]?.ToString()),

                CreatedAtUtc =
                    DateTime.UtcNow
            };
        }

        private static DateTime BuildReportDateTime(string? dateValue,string? timeValue)
        {
            if (string.IsNullOrWhiteSpace(dateValue))
                return DateTime.UtcNow;

            var date =
                DateTime.ParseExact(
                    dateValue,
                    "yyyyMMdd",
                    CultureInfo.InvariantCulture);

            if (!string.IsNullOrWhiteSpace(timeValue))
            {
                var time =
                    TimeSpan.Parse(timeValue);

                date = date.Add(time);
            }

            return date;
        }

        private static PatientEntity MapToPatientEntity(IDataReader reader)
        {
            return new PatientEntity
            {
                PatientId = reader["MRNO"].ToString() ?? string.Empty,
                PatientName = reader["PATNAME"].ToString() ?? string.Empty,
                AbhaAddress = reader["ABHAADDRESS"].ToString() ?? string.Empty,
                AbhaNumber = reader["ABHANUMBER"].ToString() ?? string.Empty,
                MobileNumber = reader["PATMOBILE"].ToString() ?? string.Empty,
                Gender = reader["PATSEX"].ToString() == "M" ? "male": reader["PATSEX"].ToString() == "F" ? "female":"other",
                DateOfBirth = DateFormatterDOB(reader["PATDOB"].ToString() ?? "").dob,
                YearOfBirth = DateFormatterDOB(reader["PATDOB"].ToString() ?? "").year
            };
        }
       
        private static (string dob, int year) DateFormatterDOB(string? dob)
        {
            if (string.IsNullOrWhiteSpace(dob))
            {
                return (string.Empty, 0);
            }

            // Expecting format: YYYYMMDD (e.g., 19950515)
            if (dob.Length != 8 || !int.TryParse(dob, out _))
            {
                return (string.Empty, 0);
            }

            var yearPart = dob.Substring(0, 4);
            var month = dob.Substring(4, 2);
            var day = dob.Substring(6, 2);

            var year = int.Parse(yearPart);
            var formattedDob = $"{yearPart}-{month}-{day}";

            return (formattedDob, year);
        }

        private static void AddParameter(IDbCommand command, string name, DbType dbType, object value)
        {
            var parameter = command.CreateParameter();
            parameter.ParameterName = name;
            parameter.DbType = dbType;
            parameter.Value = value ?? DBNull.Value;
            command.Parameters.Add(parameter);
        }

        private static async Task<IDataReader> ExecuteReaderAsync(IDbCommand command)
        {
            if (command is SqlCommand sqlCommand)
            {
                return await sqlCommand.ExecuteReaderAsync();
            }
            return command.ExecuteReader();
        }

        private static async Task<object?> ExecuteScalarAsync(IDbCommand command)
        {
            if (command is SqlCommand sqlCommand)
            {
                return await sqlCommand.ExecuteScalarAsync();
            }
            return command.ExecuteScalar();
        }

        private static async Task<int> ExecuteNonQueryAsync(IDbCommand command)
        {
            if (command is SqlCommand sqlCommand)
            {
                return await sqlCommand.ExecuteNonQueryAsync();
            }
            return command.ExecuteNonQuery();
        }

    }
}
