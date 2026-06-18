using Microsoft.Data.SqlClient;

namespace NewsRecapPortal.Services
{
    public interface ISPService
    {
        List<T> GetDataFromQuery<T>(string query, List<SqlParameter> parameters);
        List<T> GetListFromSP<T>(string spName, List<SqlParameter> parameters);
    }
}
