// ============================================================================
// Tệp: Database.cs
// Dự án: Ngọc Rồng Hoàn Ký Server (C# / .NET 10)
// Tác giả: Nhật Vũ
// Điện thoại: 0348253995
// Email: nhatvu.nvstudio@gmail.com
// Công dụng: Mở kết nối MySQL theo cấu hình, cung cấp hàm truy vấn và thực thi
//            câu lệnh tham số hóa dùng chung cho toàn bộ tầng dữ liệu.
// ============================================================================

using MySqlConnector;
using NgocRongHoanKy.Server;

namespace NgocRongHoanKy.Database;

public static class Database
{
    private static string _connectionString = string.Empty;
    private static bool _initialized;

    public static void Initialize(ServerConfig config)
    {
        _connectionString = config.Database.BuildConnectionString();
        _initialized = true;
    }

    public static bool IsInitialized => _initialized;

    public static MySqlConnection OpenConnection()
    {
        if (!_initialized)
        {
            throw new InvalidOperationException("Cơ sở dữ liệu chưa được khởi tạo.");
        }
        var connection = new MySqlConnection(_connectionString);
        connection.Open();
        return connection;
    }

    public static List<Dictionary<string, object?>> Query(string sql, params MySqlParameter[] parameters)
    {
        var rows = new List<Dictionary<string, object?>>();
        using var connection = OpenConnection();
        using var command = new MySqlCommand(sql, connection);
        foreach (var parameter in parameters)
        {
            command.Parameters.Add(parameter);
        }
        using var reader = command.ExecuteReader();
        while (reader.Read())
        {
            var row = new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < reader.FieldCount; i++)
            {
                row[reader.GetName(i)] = reader.IsDBNull(i) ? null : reader.GetValue(i);
            }
            rows.Add(row);
        }
        return rows;
    }

    public static Dictionary<string, object?>? QueryFirst(string sql, params MySqlParameter[] parameters)
    {
        var rows = Query(sql, parameters);
        return rows.Count > 0 ? rows[0] : null;
    }

    public static int Execute(string sql, params MySqlParameter[] parameters)
    {
        using var connection = OpenConnection();
        using var command = new MySqlCommand(sql, connection);
        foreach (var parameter in parameters)
        {
            command.Parameters.Add(parameter);
        }
        return command.ExecuteNonQuery();
    }

    public static long ExecuteInsert(string sql, params MySqlParameter[] parameters)
    {
        using var connection = OpenConnection();
        using var command = new MySqlCommand(sql, connection);
        foreach (var parameter in parameters)
        {
            command.Parameters.Add(parameter);
        }
        command.ExecuteNonQuery();
        return command.LastInsertedId;
    }

    public static MySqlParameter Param(string name, object? value) =>
        new(name, value ?? DBNull.Value);
}
