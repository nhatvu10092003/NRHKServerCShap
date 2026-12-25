// ============================================================================
// Tệp: SecurityRepository.cs
// Dự án: Ngọc Rồng Hoàn Ký Server (C# / .NET 10)
// Tác giả: Nhật Vũ
// Điện thoại: 0348253995
// Email: nhatvu.nvstudio@gmail.com
// Công dụng: Đọc và ghi bảng cấu hình bảo mật nr_security (mô-đun ma trận PC và phiên
//            bản ứng dụng PC) cùng danh sách tên thư viện hợp lệ nr_isvaliddll.
// ============================================================================

using NgocRongHoanKy.Database;
using NgocRongHoanKy.Models;

namespace NgocRongHoanKy.Repositories;

public sealed class SecurityData
{
    public int Id { get; set; }
    public string VersionPc { get; set; } = string.Empty;
    public long ModPc { get; set; }
}

public sealed class SecurityRepository
{
    public SecurityData? FindById(int id)
    {
        var row = Database.Database.QueryFirst(
            "SELECT * FROM nr_security WHERE id = @id LIMIT 1",
            Database.Database.Param("@id", id));
        if (row is null)
        {
            return null;
        }
        return new SecurityData
        {
            Id = UserData.ToInt(row.GetValueOrDefault("id")),
            VersionPc = UserData.ToStr(row.GetValueOrDefault("versionPC")),
            ModPc = UserData.ToLong(row.GetValueOrDefault("modPC"))
        };
    }

    public void Save(SecurityData data)
    {
        var existing = FindById(data.Id);
        if (existing is null)
        {
            Database.Database.Execute(
                "INSERT INTO nr_security (id, versionPC, modPC) VALUES (@id, @version, @mod)",
                Database.Database.Param("@id", data.Id),
                Database.Database.Param("@version", data.VersionPc),
                Database.Database.Param("@mod", data.ModPc));
        }
        else
        {
            Database.Database.Execute(
                "UPDATE nr_security SET versionPC = @version, modPC = @mod WHERE id = @id",
                Database.Database.Param("@version", data.VersionPc),
                Database.Database.Param("@mod", data.ModPc),
                Database.Database.Param("@id", data.Id));
        }
    }

    public List<string> FindValidDllNames()
    {
        var result = new List<string>();
        var rows = Database.Database.Query("SELECT * FROM nr_isvaliddll");
        foreach (var row in rows)
        {
            string name = UserData.ToStr(row.GetValueOrDefault("nameDll"));
            if (!string.IsNullOrWhiteSpace(name))
            {
                result.Add(name);
            }
        }
        return result;
    }
}
