// ============================================================================
// Tệp: ConsignmentRepository.cs
// Dự án: Ngọc Rồng Hoàn Ký Server (C# / .NET 10)
// Tác giả: Nhật Vũ
// Điện thoại: 0348253995
// Email: nhatvu.nvstudio@gmail.com
// Công dụng: Truy cập bảng nr_consignment_shop để nạp, thêm mới và cập nhật các
//            vật phẩm đang ký gửi bán trong sạp ký gửi.
// ============================================================================

using MySqlConnector;
using NgocRongHoanKy.Database;
using NgocRongHoanKy.Models;

namespace NgocRongHoanKy.Repositories;

/// <summary>Một bản ghi vật phẩm ký gửi trong bảng nr_consignment_shop.</summary>
public sealed class ConsignmentRecord
{
    public long Id { get; set; }
    public int SellerId { get; set; }
    public string Status { get; set; } = string.Empty;
    public int ItemId { get; set; }
    public int Quantity { get; set; }
    public string Options { get; set; } = "[]";
    public int Price { get; set; }
    public int BuyerId { get; set; } = -1;
    public DateTime? BuyTime { get; set; }
    public DateTime? ReceiveTime { get; set; }
    public DateTime? CreateTime { get; set; }
}

public sealed class ConsignmentRepository
{
    /// <summary>Tìm các vật phẩm ký gửi theo danh sách trạng thái.</summary>
    public List<ConsignmentRecord> FindByStatuses(IEnumerable<string> statuses)
    {
        var result = new List<ConsignmentRecord>();
        var parameters = new List<MySqlParameter>();
        var placeholders = new List<string>();
        int index = 0;
        foreach (string status in statuses)
        {
            string name = "@s" + index.ToString();
            placeholders.Add(name);
            parameters.Add(Database.Database.Param(name, status));
            index++;
        }
        if (placeholders.Count == 0)
        {
            return result;
        }
        string sql = "SELECT * FROM nr_consignment_shop WHERE status IN (" + string.Join(", ", placeholders) + ") ORDER BY id";
        foreach (var row in Database.Database.Query(sql, parameters.ToArray()))
        {
            result.Add(new ConsignmentRecord
            {
                Id = UserData.ToLong(row.GetValueOrDefault("id")),
                SellerId = UserData.ToInt(row.GetValueOrDefault("seller_id")),
                Status = UserData.ToStr(row.GetValueOrDefault("status")),
                ItemId = UserData.ToInt(row.GetValueOrDefault("item_id")),
                Quantity = UserData.ToInt(row.GetValueOrDefault("quantity")),
                Options = UserData.ToStr(row.GetValueOrDefault("options")),
                Price = UserData.ToInt(row.GetValueOrDefault("price")),
                BuyerId = UserData.ToInt(row.GetValueOrDefault("buyer_id")),
                BuyTime = UserData.ToDateTime(row.GetValueOrDefault("buy_time")),
                ReceiveTime = UserData.ToDateTime(row.GetValueOrDefault("receive_time")),
                CreateTime = UserData.ToDateTime(row.GetValueOrDefault("create_time"))
            });
        }
        return result;
    }

    /// <summary>Thêm một vật phẩm ký gửi mới và trả về mã bản ghi.</summary>
    public long Insert(int sellerId, string status, int itemId, int quantity, string options, int price, int buyerId, DateTime? createTime)
    {
        const string sql = "INSERT INTO nr_consignment_shop " +
                           "(seller_id, status, item_id, quantity, options, price, buyer_id, buy_time, receive_time, create_time) " +
                           "VALUES (@seller_id, @status, @item_id, @quantity, @options, @price, @buyer_id, @buy_time, @receive_time, @create_time)";
        return Database.Database.ExecuteInsert(sql,
            Database.Database.Param("@seller_id", sellerId),
            Database.Database.Param("@status", status),
            Database.Database.Param("@item_id", itemId),
            Database.Database.Param("@quantity", quantity),
            Database.Database.Param("@options", options),
            Database.Database.Param("@price", price),
            Database.Database.Param("@buyer_id", buyerId),
            Database.Database.Param("@buy_time", null),
            Database.Database.Param("@receive_time", null),
            Database.Database.Param("@create_time", createTime));
    }

    /// <summary>Cập nhật trạng thái, người mua, chỉ số và mốc thời gian của vật phẩm ký gửi.</summary>
    public void Update(long id, int buyerId, string status, string options, DateTime? buyTime, DateTime? receiveTime)
    {
        const string sql = "UPDATE nr_consignment_shop " +
                           "SET buyer_id = @buyer_id, status = @status, options = @options, " +
                           "buy_time = @buy_time, receive_time = @receive_time WHERE id = @id";
        Database.Database.Execute(sql,
            Database.Database.Param("@buyer_id", buyerId),
            Database.Database.Param("@status", status),
            Database.Database.Param("@options", options),
            Database.Database.Param("@buy_time", buyTime),
            Database.Database.Param("@receive_time", receiveTime),
            Database.Database.Param("@id", id));
    }
}
