// ============================================================================
// Tệp: UserRepository.cs
// Dự án: Ngọc Rồng Hoàn Ký Server (C# / .NET 10)
// Tác giả: Nhật Vũ
// Điện thoại: 0348253995
// Email: nhatvu.nvstudio@gmail.com
// Công dụng: Truy xuất và cập nhật bảng tài khoản nr_user: xác thực đăng nhập, đăng
//            ký, khóa tài khoản, đổi mật khẩu và tìm theo tên đăng nhập.
// ============================================================================

using NgocRongHoanKy.Database;
using NgocRongHoanKy.Models;

namespace NgocRongHoanKy.Repositories;

public sealed class UserRepository
{
    public UserData? FindByUsernameAndPassword(string username, string password)
    {
        var row = Database.Database.QueryFirst(
            "SELECT * FROM nr_user WHERE username = @username AND password = @password LIMIT 1",
            Database.Database.Param("@username", username),
            Database.Database.Param("@password", password));
        return row is null ? null : UserData.FromRow(row);
    }

    public UserData? FindByUsername(string username)
    {
        var row = Database.Database.QueryFirst(
            "SELECT * FROM nr_user WHERE username = @username LIMIT 1",
            Database.Database.Param("@username", username));
        return row is null ? null : UserData.FromRow(row);
    }

    public UserData? FindById(int id)
    {
        var row = Database.Database.QueryFirst(
            "SELECT * FROM nr_user WHERE id = @id LIMIT 1",
            Database.Database.Param("@id", id));
        return row is null ? null : UserData.FromRow(row);
    }

    public bool Register(string username, string password)
    {
        if (FindByUsername(username) is not null)
        {
            return false;
        }
        Database.Database.Execute(
            "INSERT INTO nr_user (username, password, status, gold_bar, coin, lock_gold, lock_time, activated, role, create_time) " +
            "VALUES (@username, @password, 0, 0, 0, NULL, NULL, 1, 0, NOW())",
            Database.Database.Param("@username", username),
            Database.Database.Param("@password", password));
        return true;
    }

    public void SetBanAccount(string username)
    {
        Database.Database.Execute(
            "UPDATE nr_user SET status = 1 WHERE username = @username",
            Database.Database.Param("@username", username));
    }

    public void SetGoldBar(int userId, int goldBar)
    {
        Database.Database.Execute(
            "UPDATE nr_user SET gold_bar = @gold_bar WHERE id = @id",
            Database.Database.Param("@gold_bar", goldBar),
            Database.Database.Param("@id", userId));
    }

    public void UpdateUser(string oldUsername, string oldPassword, string newUsername, string newPassword)
    {
        Database.Database.Execute(
            "UPDATE nr_user SET username = @newUsername, password = @newPassword " +
            "WHERE username = @oldUsername AND password = @oldPassword LIMIT 1",
            Database.Database.Param("@newUsername", newUsername),
            Database.Database.Param("@newPassword", newPassword),
            Database.Database.Param("@oldUsername", oldUsername),
            Database.Database.Param("@oldPassword", oldPassword));
    }

    public long GetNextId()
    {
        var row = Database.Database.QueryFirst("SELECT COALESCE(MAX(id), 0) + 1 AS next_id FROM nr_user");
        return row is null ? 1 : UserData.ToLong(row["next_id"]);
    }
}
