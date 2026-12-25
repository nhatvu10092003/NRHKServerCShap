// ============================================================================
// Tệp: ClanRepository.cs
// Dự án: Ngọc Rồng Hoàn Ký Server (C# / .NET 10)
// Tác giả: Nhật Vũ
// Điện thoại: 0348253995
// Email: nhatvu.nvstudio@gmail.com
// Công dụng: Truy xuất và lưu dữ liệu bang hội, thành viên bang hội vào các bảng
//            nr_clan và nr_clan_member trong cơ sở dữ liệu.
// ============================================================================

using MySqlConnector;
using NgocRongHoanKy.Database;
using NgocRongHoanKy.Game.Social;
using NgocRongHoanKy.Models;

namespace NgocRongHoanKy.Repositories;

public sealed class ClanRepository
{
    public List<ClanInfo> LoadClans()
    {
        var result = new List<ClanInfo>();
        foreach (var row in Database.Database.Query("SELECT * FROM nr_clan ORDER BY id"))
        {
            try
            {
                result.Add(new ClanInfo
                {
                    Id = UserData.ToInt(row.GetValueOrDefault("id")),
                    Name = UserData.ToStr(row.GetValueOrDefault("name")),
                    Abbreviation = UserData.ToStr(row.GetValueOrDefault("abbreviation")),
                    LeaderId = UserData.ToInt(row.GetValueOrDefault("leader_id")),
                    LeaderName = UserData.ToStr(row.GetValueOrDefault("leader_name")),
                    Slogan = UserData.ToStr(row.GetValueOrDefault("slogan")),
                    ImgId = UserData.ToByte(row.GetValueOrDefault("image_id")),
                    Level = UserData.ToByte(row.GetValueOrDefault("level")),
                    ClanPoint = UserData.ToInt(row.GetValueOrDefault("clan_point")),
                    PowerPoint = UserData.ToLong(row.GetValueOrDefault("power_point")),
                    MaxMember = UserData.ToByte(row.GetValueOrDefault("max_member")),
                    ItemBox = UserData.ToStr(row.GetValueOrDefault("item_box")),
                    CreateTime = UserData.ToDateTime(row.GetValueOrDefault("create_time")) ?? DateTime.Now
                });
            }
            catch
            {
                // Bỏ qua bản ghi bang hội lỗi
            }
        }
        return result;
    }

    public List<(int ClanId, ClanMemberInfo Member)> LoadMembers()
    {
        var result = new List<(int ClanId, ClanMemberInfo Member)>();
        foreach (var row in Database.Database.Query("SELECT * FROM nr_clan_member ORDER BY id"))
        {
            try
            {
                int clanId = UserData.ToInt(row.GetValueOrDefault("clan_id"));
                var member = new ClanMemberInfo
                {
                    Id = UserData.ToLong(row.GetValueOrDefault("id")),
                    PlayerId = UserData.ToInt(row.GetValueOrDefault("player_id")),
                    Name = UserData.ToStr(row.GetValueOrDefault("name")),
                    Role = UserData.ToByte(row.GetValueOrDefault("role")),
                    Head = (short)UserData.ToInt(row.GetValueOrDefault("head")),
                    Body = (short)UserData.ToInt(row.GetValueOrDefault("body")),
                    Leg = (short)UserData.ToInt(row.GetValueOrDefault("leg")),
                    PowerPoint = UserData.ToLong(row.GetValueOrDefault("power_point")),
                    Donate = UserData.ToInt(row.GetValueOrDefault("donate")),
                    ReceiveDonate = UserData.ToInt(row.GetValueOrDefault("receive_donate")),
                    ClanPoint = UserData.ToInt(row.GetValueOrDefault("clan_point")),
                    CurrClanPoint = UserData.ToInt(row.GetValueOrDefault("current_point")),
                    ClanReward = UserData.ToStr(row.GetValueOrDefault("clan_reward")),
                    JoinTime = UserData.ToDateTime(row.GetValueOrDefault("join_time")) ?? DateTime.Now
                };
                if (string.IsNullOrWhiteSpace(member.ClanReward))
                {
                    member.ClanReward = "[]";
                }
                result.Add((clanId, member));
            }
            catch
            {
                // Bỏ qua bản ghi thành viên lỗi
            }
        }
        return result;
    }

    public int InsertClan(ClanInfo clan)
    {
        const string sql = "INSERT INTO nr_clan (name, abbreviation, leader_id, leader_name, slogan, image_id, " +
            "level, clan_point, power_point, max_member, item_box, create_time) VALUES " +
            "(@name, @abbreviation, @leader_id, @leader_name, @slogan, @image_id, @level, @clan_point, " +
            "@power_point, @max_member, @item_box, @create_time)";
        var parameters = new[]
        {
            Database.Database.Param("@name", clan.Name),
            Database.Database.Param("@abbreviation", clan.Abbreviation),
            Database.Database.Param("@leader_id", clan.LeaderId),
            Database.Database.Param("@leader_name", clan.LeaderName),
            Database.Database.Param("@slogan", clan.Slogan),
            Database.Database.Param("@image_id", (int)clan.ImgId),
            Database.Database.Param("@level", (int)clan.Level),
            Database.Database.Param("@clan_point", clan.ClanPoint),
            Database.Database.Param("@power_point", clan.PowerPoint),
            Database.Database.Param("@max_member", (int)clan.MaxMember),
            Database.Database.Param("@item_box", string.IsNullOrEmpty(clan.ItemBox) ? "[]" : clan.ItemBox),
            Database.Database.Param("@create_time", clan.CreateTime)
        };
        return (int)Database.Database.ExecuteInsert(sql, parameters);
    }

    public long InsertMember(int clanId, ClanMemberInfo member)
    {
        const string sql = "INSERT INTO nr_clan_member (clan_id, player_id, name, role, head, body, leg, " +
            "power_point, donate, receive_donate, clan_point, current_point, clan_reward, join_time) VALUES " +
            "(@clan_id, @player_id, @name, @role, @head, @body, @leg, @power_point, @donate, " +
            "@receive_donate, @clan_point, @current_point, @clan_reward, @join_time)";
        var parameters = new MySqlParameter[]
        {
            Database.Database.Param("@clan_id", clanId),
            Database.Database.Param("@player_id", member.PlayerId),
            Database.Database.Param("@name", member.Name),
            Database.Database.Param("@role", (int)member.Role),
            Database.Database.Param("@head", (int)member.Head),
            Database.Database.Param("@body", (int)member.Body),
            Database.Database.Param("@leg", (int)member.Leg),
            Database.Database.Param("@power_point", member.PowerPoint),
            Database.Database.Param("@donate", member.Donate),
            Database.Database.Param("@receive_donate", member.ReceiveDonate),
            Database.Database.Param("@clan_point", member.ClanPoint),
            Database.Database.Param("@current_point", member.CurrClanPoint),
            Database.Database.Param("@clan_reward", string.IsNullOrEmpty(member.ClanReward) ? "[]" : member.ClanReward),
            Database.Database.Param("@join_time", member.JoinTime)
        };
        return Database.Database.ExecuteInsert(sql, parameters);
    }

    public void UpdateClan(ClanInfo clan)
    {
        const string sql = "UPDATE nr_clan SET abbreviation = @abbreviation, leader_id = @leader_id, " +
            "leader_name = @leader_name, slogan = @slogan, image_id = @image_id, level = @level, " +
            "clan_point = @clan_point, power_point = @power_point, max_member = @max_member, " +
            "item_box = @item_box WHERE id = @id";
        var parameters = new[]
        {
            Database.Database.Param("@abbreviation", clan.Abbreviation),
            Database.Database.Param("@leader_id", clan.LeaderId),
            Database.Database.Param("@leader_name", clan.LeaderName),
            Database.Database.Param("@slogan", clan.Slogan),
            Database.Database.Param("@image_id", (int)clan.ImgId),
            Database.Database.Param("@level", (int)clan.Level),
            Database.Database.Param("@clan_point", clan.ClanPoint),
            Database.Database.Param("@power_point", clan.PowerPoint),
            Database.Database.Param("@max_member", (int)clan.MaxMember),
            Database.Database.Param("@item_box", string.IsNullOrEmpty(clan.ItemBox) ? "[]" : clan.ItemBox),
            Database.Database.Param("@id", clan.Id)
        };
        Database.Database.Execute(sql, parameters);
    }

    public void UpdateMember(ClanMemberInfo member)
    {
        const string sql = "UPDATE nr_clan_member SET role = @role, head = @head, body = @body, leg = @leg, " +
            "power_point = @power_point, donate = @donate, receive_donate = @receive_donate, " +
            "clan_point = @clan_point, current_point = @current_point, clan_reward = @clan_reward " +
            "WHERE id = @id";
        var parameters = new[]
        {
            Database.Database.Param("@role", (int)member.Role),
            Database.Database.Param("@head", (int)member.Head),
            Database.Database.Param("@body", (int)member.Body),
            Database.Database.Param("@leg", (int)member.Leg),
            Database.Database.Param("@power_point", member.PowerPoint),
            Database.Database.Param("@donate", member.Donate),
            Database.Database.Param("@receive_donate", member.ReceiveDonate),
            Database.Database.Param("@clan_point", member.ClanPoint),
            Database.Database.Param("@current_point", member.CurrClanPoint),
            Database.Database.Param("@clan_reward", string.IsNullOrEmpty(member.ClanReward) ? "[]" : member.ClanReward),
            Database.Database.Param("@id", member.Id)
        };
        Database.Database.Execute(sql, parameters);
    }

    public void DeleteMemberById(long id)
    {
        Database.Database.Execute(
            "DELETE FROM nr_clan_member WHERE id = @id",
            Database.Database.Param("@id", id));
    }

    public void DeleteClan(int clanId)
    {
        Database.Database.Execute(
            "DELETE FROM nr_clan_member WHERE clan_id = @clan_id",
            Database.Database.Param("@clan_id", clanId));
        Database.Database.Execute(
            "DELETE FROM nr_clan WHERE id = @id",
            Database.Database.Param("@id", clanId));
    }
}
