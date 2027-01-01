// ============================================================================
// Tệp: MessageHandler.cs
// Dự án: Ngọc Rồng Hoàn Ký Server (C# / .NET 10)
// Tác giả: Nhật Vũ
// Điện thoại: 0348253995
// Email: nhatvu.nvstudio@gmail.com
// Công dụng: Điều phối xử lý gói tin từ máy khách theo từng lệnh: đăng nhập, tạo
//            nhân vật, tải tài nguyên, cập nhật dữ liệu, trò chuyện và di chuyển.
// ============================================================================

using NgocRongHoanKy.Constants;
using NgocRongHoanKy.Game.Extras;
using NgocRongHoanKy.Game.Items;
using NgocRongHoanKy.Game.Npcs;
using NgocRongHoanKy.Game.Players;
using NgocRongHoanKy.Game.World;
using NgocRongHoanKy.Server;
using NgocRongHoanKy.Utils;

namespace NgocRongHoanKy.Network;

public sealed partial class MessageHandler : IMessageHandler
{
    private readonly Session _session;
    private Service? _service;
    private Player? _player;

    public MessageHandler(Session session)
    {
        _session = session;
    }

    public void SetService(IService service) => _service = service as Service;

    public void SetChar(Player player) => _player = player;

    public void OnConnectOk()
    {
    }

    public void OnDisconnected()
    {
        _player = null;
    }

    public void Close()
    {
        _player = null;
        _service = null;
    }

    public void OnMessage(Message message)
    {
        if (message is null || !_session.IsConnected)
        {
            return;
        }
        byte command = message.Command;
        try
        {
            switch (command)
            {
                case Command.MULTI_LAYER_CHALLENGE:
                case Command.MULTI_LAYER_RESPONSE:
                    Security.MultiLayerMessageHandler.HandleMessage(_session, message);
                    break;
                case Command.SUB_COMMAND:
                    HandleSubCommand(message);
                    break;
                case Command.PING:
                    _session.SendPing();
                    break;
                case Command.LOGIN2:
                    _session.GuestLogin();
                    break;
                case Command.NOT_LOGIN:
                    HandleNotLogin(message);
                    break;
                case Command.NOT_MAP:
                    HandleNotMap(message);
                    break;
                case Command.FINISH_UPDATE:
                    _session.FinishUpdate(message);
                    break;
                case Command.MATRIX_CHALLENGE:
                    _session.HandleMatrixChallengeResponse(message);
                    break;
                case Command.ANDROID_PACK:
                    _session.SetDeviceInfo(message);
                    break;
                case Command.GET_IMAGE_SOURCE:
                    _session.GetImageSource(message);
                    break;
                case Command.UPDATE_DATA:
                    if (_session.User is not null)
                    {
                        _service?.UpdateData();
                    }
                    break;
                case Command.PLAYER_LOAD_BODY:
                    if (_player is not null)
                    {
                        int playerId = message.Reader.ReadInt();
                        var target = _player.Zone?.Players.FirstOrDefault(p => p.Id == playerId);
                        if (target is not null)
                        {
                            _service?.PlayerLoadBody(target);
                        }
                    }
                    break;
                case Command.CHAT_MAP:
                    if (_player is not null)
                    {
                        string text = message.Reader.ReadUTF() ?? string.Empty;
                        _player.ChatMap(text);
                    }
                    break;
                case Command.REQUEST_ICON:
                    if (_session.User is not null)
                    {
                        int id = message.Reader.ReadInt();
                        _service?.RequestIcon(id);
                    }
                    break;
                case Command.BACKGROUND_TEMPLATE:
                    if (_session.User is not null)
                    {
                        short id = message.Reader.ReadShort();
                        _service?.RequestBackgroundItem(id);
                    }
                    break;
                case Command.REQUEST_NPCTEMPLATE:
                    if (_session.User is not null && message.Reader.Available > 0)
                    {
                        byte id = message.Reader.ReadByte();
                        _service?.RequestMobTemplate(id);
                    }
                    break;
                case Command.GET_EFFDATA:
                    if (_session.User is not null)
                    {
                        short id = message.Reader.ReadShort();
                        _service?.RequestEffectData(id);
                    }
                    break;
                case Command.GET_IMG_BY_NAME:
                    if (_session.User is not null)
                    {
                        string name = message.Reader.ReadUTF() ?? string.Empty;
                        _service?.GetImgByName(name);
                    }
                    break;
                case Command.GET_BAG:
                    if (_session.User is not null)
                    {
                        byte id = message.Reader.ReadByte();
                        _service?.GetBag(id);
                    }
                    break;
                case Command.TASK_GET:
                    if (_session.User is not null)
                    {
                        _service?.SendTask();
                    }
                    break;
                case Command.ITEM_BAG_REFRESH:
                    if (_session.User is not null)
                    {
                        using var reply = new Message(Command.ITEM_BAG_REFRESH);
                        reply.Writer.WriteByte(0);
                        reply.Writer.Flush();
                        _session.SendMessage(reply);
                    }
                    break;
                default:
                    if (_session.User is not null && HandleItemsNpcCommand(message, command))
                    {
                        break;
                    }
                    if (_session.User is not null && HandleCombiningCommand(message, command))
                    {
                        break;
                    }
                    if (_session.User is not null && HandleAchievementsCommand(message, command))
                    {
                        break;
                    }
                    if (_session.User is not null && HandleSocialCommand(message, command))
                    {
                        break;
                    }
                    if (_session.User is not null && HandleExtrasCommand(message, command))
                    {
                        break;
                    }
                    if (_session.User is not null && HandleWorldCommand(message, command))
                    {
                        break;
                    }
                    if (_session.User is not null && HandleCombatCommand(message, command))
                    {
                        break;
                    }
                    Log.Debug($"Client {_session.Id}: lệnh chưa được hỗ trợ {command}");
                    break;
            }
        }
        catch (Exception ex)
        {
            Log.Error($"MessageHandler.OnMessage cmd={command}", ex);
        }
    }

    private void HandleNotLogin(Message message)
    {
        if (_session.User is not null)
        {
            return;
        }
        byte command = message.Reader.ReadByte();
        switch (command)
        {
            case Command.LOGIN:
                _session.Login(message);
                break;
            case Command.CLIENT_INFO:
                _session.SetClientType(message);
                break;
            case Command.REGISTER:
                _session.UpdateUser(message);
                break;
            default:
                Log.Debug($"Client {_session.Id}: NOT_LOGIN con={command}");
                break;
        }
    }

    private void HandleNotMap(Message message)
    {
        byte command = message.Reader.ReadByte();
        switch (command)
        {
            case Command.CLEAR_TASK:
                _session.LastConfirm = JavaTime.CurrentTimeMillis();
                break;
            case Command.UPDATE_MAP:
                if (_session.User is not null)
                {
                    _service?.UpdateMap();
                }
                break;
            case Command.UPDATE_SKILL:
                if (_session.User is not null)
                {
                    _service?.UpdateSkill();
                }
                break;
            case Command.UPDATE_ITEM:
                if (_session.User is not null)
                {
                    _service?.UpdateItem(0);
                    _service?.UpdateItem(1);
                    _service?.UpdateItem(2);
                    _service?.UpdateItem(100);
                }
                break;
            case Command.REQUEST_MAPTEMPLATE:
                if (_session.User is not null)
                {
                    int mapId = message.Reader.ReadUnsignedByte();
                    _service?.RequestMapTemplate(mapId);
                }
                break;
            case Command.CLIENT_OK:
                break;
            case Command.CREATE_PLAYER:
                if (_session.User is not null)
                {
                    _session.CreateChar(message);
                }
                break;
            case Command.INPUT_CARD:
                _service?.SendThongBao(DragonBallServer.Current.Config.Game.Messages.InputCard);
                break;
            case Command.ITEM_SPLIT:
                if (_session.User is not null)
                {
                    Player? splitPlayer = _player ?? _session.Player;
                    if (splitPlayer is not null)
                    {
                        ItemUseService.ItemSplit(splitPlayer, message);
                    }
                }
                break;
            default:
                Log.Debug($"Client {_session.Id}: NOT_MAP con={command}");
                break;
        }
    }

    private void HandleSubCommand(Message message)
    {
        byte command = message.Reader.ReadByte();
        if (_session.User is null)
        {
            return;
        }
        Player? player = _player ?? _session.Player;
        try
        {
            switch (command)
            {
                case Command.ME_LOAD_INFO:
                    _service?.LoadInfo();
                    break;
                case Command.ME_LOAD_SKILL:
                    _service?.LoadSkill();
                    break;
                case Command.ME_LOAD_HP:
                    _service?.LoadHP();
                    break;
                case Command.ME_LOAD_MP:
                    _service?.LoadMP();
                    break;
                case Command.POTENTIAL_UP:
                    if (player is not null && message.Reader.Available >= 3)
                    {
                        byte type = message.Reader.ReadByte();
                        short num = message.Reader.ReadShort();
                        player.PotentialUp(type, num);
                    }
                    break;
                case Command.GET_PLAYER_MENU:
                    if (player is not null && message.Reader.Available >= 4)
                    {
                        int targetId = message.Reader.ReadInt();
                        NpcMenuService.PlayerMenu(player, targetId);
                    }
                    break;
                case Command.PLAYER_MENU_ACTION:
                    if (player is not null && message.Reader.Available >= 6)
                    {
                        int targetId = message.Reader.ReadInt();
                        short select = message.Reader.ReadShort();
                        player.PlayerMenuTargetId = targetId;
                        NpcMenuService.PlayerMenuAction(player, select);
                    }
                    break;
                case Command.SKILL_UP:
                    if (player is not null && message.Reader.Available >= 3)
                    {
                        short templateId = message.Reader.ReadShort();
                        byte point = message.Reader.ReadByte();
                        player.UpSkill(templateId, point);
                    }
                    break;
                case Command.BAG_SORT:
                    ItemUseService.BagSort(player!, message);
                    break;
                case Command.BOX_SORT:
                    ItemUseService.BoxSort(player!, message);
                    break;
                case Command.BOX_COIN_IN:
                    if (player is not null && message.Reader.Available >= 4)
                    {
                        player.InputBoxCoin(message.Reader.ReadInt());
                    }
                    break;
                case Command.BOX_COIN_OUT:
                    if (player is not null && message.Reader.Available >= 4)
                    {
                        player.OutputBoxCoin(message.Reader.ReadInt());
                    }
                    break;
                case Command.REQUEST_ITEM:
                    if (player is not null && message.Reader.Available >= 1)
                    {
                        byte typeUI = message.Reader.ReadByte();
                        if (typeUI == 0)
                        {
                            player.Service.SetItemBody();
                        }
                        else if (typeUI == 2)
                        {
                            player.Service.SetItemBox();
                        }
                        else
                        {
                            player.Service.SetItemBag();
                        }
                    }
                    break;
                case Command.USE_BOOK_SKILL:
                    if (player is not null && message.Reader.Available >= 1)
                    {
                        byte index = message.Reader.ReadByte();
                        if (index >= 0 && index < player.ItemBag.Length && player.ItemBag[index] is { } book)
                        {
                            ItemUseService.UseBookSkill(player, book);
                        }
                    }
                    break;
                case Command.SAVE_RMS:
                    if (player is not null)
                    {
                        RmsService.Save(player, message.Reader);
                    }
                    break;
                case Command.LOAD_RMS:
                    if (player is not null)
                    {
                        RmsService.Load(player, message.Reader);
                    }
                    break;
                case Command.ENEMY_LIST:
                    HandleSubCommandMinus99(message, player);
                    break;
                default:
                    Log.Debug($"Client {_session.Id}: SUB_COMMAND con={command}");
                    break;
            }
        }
        catch (Exception ex)
        {
            Log.Error($"MessageHandler.HandleSubCommand cmd={command}", ex);
        }
    }

    private void HandleSubCommandMinus99(Message message, Player? player)
    {
        if (player is null || message.Reader.Available < 1)
        {
            return;
        }
        byte type = message.Reader.ReadByte();
        switch (type)
        {
            case 5:
                if (message.Reader.Available >= 1)
                {
                    message.Reader.ReadByte();
                    if (player is not null)
                    {
                        ItemUseService.BagSort(player, message);
                    }
                }
                break;
            case 6:
            {
                var bossList = BossManager.GetBossInfo(player);
                var bossInfo = Service.MessageSubCommand(-99);
                bossInfo.Writer.WriteByte(6);
                bossInfo.Writer.WriteInt(bossList.Count);
                foreach (var boss in bossList)
                {
                    bossInfo.Writer.WriteShort(boss.Head);
                    bossInfo.Writer.WriteUTF(boss.Name);
                    bossInfo.Writer.WriteUTF(boss.MapName);
                }
                bossInfo.Writer.Flush();
                _session.SendMessage(bossInfo);
                break;
            }
            case 7:
                _session.SendPing();
                break;
            case 8:
                if (message.Reader.Available >= 4 && player.GetItemInBag(2309) is not null)
                {
                    int mapId = message.Reader.ReadInt();
                    if (player.CheckCanEnter(mapId) && ServerData.Current?.GetMap(mapId) is not null)
                    {
                        short x = 1018;
                        short y = 264;
                        if (mapId == 154)
                        {
                            x = 700;
                            y = 744;
                        }
                        player.TeleportToMap(mapId, x, y);
                    }
                }
                break;
            case 9:
                if (message.Reader.Available >= 2)
                {
                    string who = message.Reader.ReadUTF() ?? string.Empty;
                    string details = message.Reader.ReadUTF() ?? string.Empty;
                    Log.Debug($"ClientLog {who}: {details}");
                }
                break;
            case 10:
                if (message.Reader.Available >= 1)
                {
                    byte typeVoice = message.Reader.ReadByte();
                    VoiceChatService.HandleClientPacket(player, typeVoice, message.Reader);
                }
                break;
            case 11:
                if (message.Reader.Available >= 4)
                {
                    player.VoiceSetting.ReadFrom(message.Reader);
                }
                break;
            case 12:
                if (message.Reader.Available >= 4)
                {
                    int messageId = message.Reader.ReadInt();
                    VoiceGlobalChatService.SendStoredMessage(player, messageId);
                }
                break;
            default:
                Log.Debug($"Client {_session.Id}: SUB_COMMAND -99 type={type}");
                break;
        }
    }
}
