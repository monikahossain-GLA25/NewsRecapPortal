using Microsoft.Data.SqlClient;
using System.Data;
using System.Reflection;

namespace NewsRecapPortal.Services
{
    public class SPService : ISPService
    {
        private readonly string _connection;

        public SPService(IConfiguration configuration)
        {
            _connection = configuration.GetConnectionString("DefaultConnection")
                ?? throw new InvalidOperationException("DefaultConnection was not found in appsettings.json.");
        }

        public List<T> GetDataFromQuery<T>(string query, List<SqlParameter> parameters)
        {
            List<T> list = new List<T>();

            using SqlConnection con = new SqlConnection(_connection);
            using SqlCommand cmd = new SqlCommand(AddMaxDopHint(query), con);

            cmd.CommandType = CommandType.Text;
            cmd.CommandTimeout = 300;

            if (parameters != null && parameters.Any())
                cmd.Parameters.AddRange(parameters.ToArray());

            con.Open();

            using SqlDataReader reader = cmd.ExecuteReader();

            while (reader.Read())
            {
                T obj = Activator.CreateInstance<T>();

                foreach (PropertyInfo prop in typeof(T).GetProperties())
                {
                    if (!HasColumn(reader, prop.Name))
                        continue;

                    object value = reader[prop.Name];

                    if (value == DBNull.Value)
                        continue;

                    Type propType = Nullable.GetUnderlyingType(prop.PropertyType) ?? prop.PropertyType;

                    if (propType.IsEnum)
                    {
                        value = Enum.ToObject(propType, value);
                    }
                    else
                    {
                        value = Convert.ChangeType(value, propType);
                    }

                    prop.SetValue(obj, value);
                }

                list.Add(obj);
            }

            return list;
        }

        public List<T> GetListFromSP<T>(string spName, List<SqlParameter> parameters)
        {
            List<T> list = new List<T>();

            using SqlConnection con = new SqlConnection(_connection);
            using SqlCommand cmd = new SqlCommand(spName, con);

            cmd.CommandType = CommandType.StoredProcedure;
            cmd.CommandTimeout = 300;

            if (parameters != null && parameters.Any())
                cmd.Parameters.AddRange(parameters.ToArray());

            con.Open();

            using SqlDataReader reader = cmd.ExecuteReader();

            while (reader.Read())
            {
                T obj = Activator.CreateInstance<T>();

                foreach (PropertyInfo prop in typeof(T).GetProperties())
                {
                    if (!HasColumn(reader, prop.Name))
                        continue;

                    object value = reader[prop.Name];

                    if (value == DBNull.Value)
                        continue;

                    Type propType = Nullable.GetUnderlyingType(prop.PropertyType) ?? prop.PropertyType;

                    if (propType.IsEnum)
                    {
                        value = Enum.ToObject(propType, value);
                    }
                    else
                    {
                        value = Convert.ChangeType(value, propType);
                    }

                    prop.SetValue(obj, value);
                }

                list.Add(obj);
            }

            return list;
        }

        private static string AddMaxDopHint(string query)
        {
            if (string.IsNullOrWhiteSpace(query))
                return query;

            // Do not add duplicate OPTION if query already has one.
            if (query.Contains("OPTION", StringComparison.OrdinalIgnoreCase))
                return query;

            string cleanedQuery = query.Trim();

            // Remove final semicolon before adding OPTION.
            while (cleanedQuery.EndsWith(";"))
            {
                cleanedQuery = cleanedQuery[..^1].TrimEnd();
            }

            return cleanedQuery + " OPTION (MAXDOP 1);";
        }

        private bool HasColumn(IDataRecord dr, string columnName)
        {
            for (int i = 0; i < dr.FieldCount; i++)
            {
                if (dr.GetName(i).Equals(columnName, StringComparison.OrdinalIgnoreCase))
                    return true;
            }

            return false;
        }
    }
}