using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System.Threading;
using NUnit.Framework;
using OpenPKO.Client.Messages;
using OpenPKO.Client.Messages.Events;
using OpenPKO.Client.Messages.Account.Commands;
using OpenPKO.Client.Messages.Account.Events;
using OpenPKO.Client.Messages.Ships.Commands;
using OpenPKO.Client.Messages.Ships.Data;
using OpenPKO.Client.Messages.Ships.Events;
using OpenPKO.Client.Messages.Chat;
using OpenPKO.Client.Messages.Forge.Commands;
using OpenPKO.Client.Messages.Forge.Data;
using OpenPKO.Client.Messages.Forge.Events;
using OpenPKO.Client.Messages.Craft.Commands;
using OpenPKO.Client.Messages.Craft.Data;
using OpenPKO.Client.Messages.Craft.Events;
using OpenPKO.Client.Messages.Storage.Data;
using OpenPKO.Client.Messages.Trade.Commands;
using OpenPKO.Client.Messages.Trade.Data;
using OpenPKO.Client.Messages.Trade.Events;
using OpenPKO.Client.Messages.Stall.Commands;
using OpenPKO.Client.Messages.Stall.Data;
using OpenPKO.Client.Messages.Stall.Events;
using OpenPKO.Client.Messages.Chat.Commands;
using OpenPKO.Client.Messages.Chat.Events;
using OpenPKO.Client.Messages.Friends.Data;
using OpenPKO.Client.Messages.Friends.Events;
using OpenPKO.Client.Messages.Guild.Commands;
using OpenPKO.Client.Messages.Guild.Data;
using OpenPKO.Client.Messages.Guild.Events;
using OpenPKO.Client.Messages.Inventory.Commands;
using OpenPKO.Client.Messages.Inventory.Data;
using OpenPKO.Client.Messages.Inventory.Events;
using OpenPKO.Client.Messages.NpcDialog.Commands;
using OpenPKO.Client.Messages.NpcDialog.Data;
using OpenPKO.Client.Messages.NpcDialog.Events;
using OpenPKO.Client.Messages.NpcShop.Commands;
using OpenPKO.Client.Messages.NpcShop.Data;
using OpenPKO.Client.Messages.NpcShop.Events;
using OpenPKO.Client.Messages.Bank.Commands;
using OpenPKO.Client.Messages.Bank.Events;
using OpenPKO.Client.Messages.BlackMarket.Commands;
using OpenPKO.Client.Messages.BlackMarket.Data;
using OpenPKO.Client.Messages.BlackMarket.Events;
using OpenPKO.Client.Messages.SeaTrade.Commands;
using OpenPKO.Client.Messages.SeaTrade.Data;
using OpenPKO.Client.Messages.SeaTrade.Events;
using OpenPKO.Client.Messages.Party.Commands;
using OpenPKO.Client.Messages.Party.Data;
using OpenPKO.Client.Messages.Party.Events;
using OpenPKO.Client.Messages.Play.Commands;
using OpenPKO.Client.Messages.Play.Data;
using OpenPKO.Client.Messages.Play.Events;
using OpenPKO.Client.Messages.Quests.Commands;
using OpenPKO.Client.Messages.Quests.Data;
using OpenPKO.Client.Messages.Quests.Events;
using OpenPKO.Client.Messages.Repair.Commands;
using OpenPKO.Client.Messages.Repair.Events;
using OpenPKO.Contracts;
using OpenPKO.Legacy.Protocol;
using OpenPKO.Legacy.Protocol.Crypto;
using OpenPKO.Legacy.Protocol.Messages.Characters;
using OpenPKO.Legacy.Protocol.Messages.Account;
using OpenPKO.Legacy.Protocol.Messages.Boats;
using OpenPKO.Legacy.Protocol.Messages.Chat;
using OpenPKO.Legacy.Protocol.Messages.Friends;
using OpenPKO.Legacy.Protocol.Messages.CharacterTrade;
using OpenPKO.Legacy.Protocol.Messages.Forge;
using OpenPKO.Legacy.Protocol.Messages.LifeSkill;
using OpenPKO.Legacy.Protocol.Messages.Mission;
using OpenPKO.Legacy.Protocol.Messages.Party;
using OpenPKO.Legacy.Protocol.Messages.Play;
using OpenPKO.Legacy.Protocol.Messages.Repair;
using OpenPKO.Legacy.Protocol.Messages.Stall;
using OpenPKO.Legacy.Protocol.Messages.Talk;
using OpenPKO.Legacy.Protocol.Messages.Trade;
using OpenPKO.Legacy.Protocol.Packets;
using OpenPKO.Legacy.Protocol.Transport;
using OpenPKO.Logging;

namespace OpenPKO.Client.LegacyBridge.Tests
{
    public class ServerConnectionTests
    {
        private const string CapturedShipInfoBytes =
            "B0002F8A000750726F62653600000A53776F7264666973680000023000000E417267656E74204861" +
            "72626F720001019577733940001342696F2053776F7264666973682048756C6C0000000000000015" +
            "4C6967687420426174746C657368697020426F77000000000000000F42696F205468726173682031" +
            "303000000000000000000000000000000000000000174F534D2050656E6574726174696E67204361" +
            "6E6E6F6E0000000C46697368696E67204E65740000007332000000CA0000012F000012FC000012FC" +
            "000001C20000000000000058000004B0000004B000000001000000640018";

        private const string CapturedShipBuildChangeBytes =
            "00000000000100000A53776F7264666973680000023000000E417267656E7420486172626F72000101957773394000134269" +
            "6F2053776F7264666973682048756C6C000200000000000B47616C6C657920426F77000100000000000F42696F2054687261" +
            "736820313130000000000000000000000000000000000002000D4F534D204465766F75726572000100" +
            "0F4D656368616E6963616C2041726D0000007F78000000E300000155000012FC000012FC000001CC00000000000000580000" +
            "053200000532000000010000006D0018";

        private const string CapturedShipBuildStartBytes =
            "00000000000100000A53776F7264666973680000023000000E417267656E7420486172626F72000101957773394000134269" +
            "6F2053776F7264666973682048756C6C00000000000000154C6967687420426174746C657368697020426F77000000000000" +
            "000F42696F205468726173682031303000000000000000000000000000000000000000174F534D2050656E6574726174696E" +
            "672043616E6E6F6E0000000C46697368696E67204E65740000007332000000CA0000012F000012FC000012FC000001C20000" +
            "000000000058000004B0000004B000000001000000640018";

        private const string Host = "127.0.0.1";
        private const int Port = 1973;
        private const string Account = "blackbeard";
        private const string Password = "parrot123";
        private const int WrongPassword = 1002;
        private const int FullWidthColon = 0xFF1A;
        private const int FullWidthColonLowByte = 0x1A;
        private const int UnknownFailure = 1400;
        private const ushort InvalidCharacter = 524;
        private const ushort EnterFailed = 8;
        private const ushort NotPlaying = 3;
        private const int ServerBusy = 532;
        private const int WrongSecurityCode = 534;
        private const int GuildLeader = 530;
        private const int CharacterOnline = 538;
        private const byte SeenNew = 0;
        private const byte SeenSwitch = 1;
        private const byte EnteredAtEdge = 0;
        private const byte EnteredByCarry = 1;
        private const uint CrabWorldId = 0xB00028CA;
        private const uint ShipWorldId = 0xB00028D0;
        private const uint DockWorldId = 0xB00028D1;
        private const byte SkillAction = 2;
        private const int RightHandLink = 9;
        private const int WingsLink = 14;
        private const int FairyLink = 16;
        private const int FairyAppearanceLink = 24;
        private const short FairyOfLuck = 231;
        private const short FairyOfEvil = 237;
        private const uint NpcWorldId = 42;
        private const uint PartyMemberCharacterId = 7;
        private const short FairyOfLifeApparel = 5298;
        private const short ShortSword = 1;
        private const short RebirthWings = 128;
        private const short ShortHair = 2000;
        private const short TotemMarker = 9998;
        private const byte AlreadyActing = 1;
        private const byte TaskSync = 4;
        private const ushort UnreadMissionList = 823;
        private const byte TitleAttribute = 3;
        private const uint PinnedWorldId = 11;
        private const byte KitbagInit = 0;
        private const byte SkillBagModify = 2;
        private const byte KitbagSwitch = 5;
        private const short Sword = 289;
        private const byte GoldAttribute = 8;
        private const uint PinnedFairyWorldId = 4;

        private const string PinnedSennaStateChangeHex = "B00028DC" + "02";

        private const string PinnedStealthSyncHex =
            "0000000F" + "02FC774B" + "01" + "2B" + "01" + "00000015" + "02FC73A7";

        private const string PinnedStealthHitHex =
            "0000000F" + "00000001" + "04" + "01" + "0001" + "00" + "00" + "00" + "0000000F" + "00032BD1" + "0003EE27" +
            "0000007B" + "0000000F" + "02002E2F" + "0001" + "03" + "0001" + "02" + "0000009A" +
            "01" + "02FC73A7" + "01" + "2B" + "01" + "00000015" + "02FC73A7" + "00";

        private const string PinnedRegenerationHex =
            "0000000B" + "08" + "0001" + "01" + "00000020";

        private const string PinnedLevelEightyHex =
            "0000000B" + "04" + "0012" +
            "00" + "00000050" + "01" + "00000843" + "02" + "00000104" + "06" + "000000FA" + "07" + "00000071" +
            "0F" + "EE6B2800" + "10" + "F8F387A5" + "11" + "E9E87690" + "1F" + "00000843" + "20" + "00000104" +
            "24" + "000000A8" + "25" + "000000A8" + "28" + "00000019" + "38" + "00000843" + "39" + "00000104" +
            "3D" + "000000A8" + "3E" + "000000A8" + "41" + "00000019";

        private const string PinnedSwordsmanHex =
            "0000000B" + "04" + "0007" +
            "04" + "00000001" + "1F" + "0000008C" + "23" + "00000005" + "28" + "00000003" + "38" + "0000008C" +
            "3C" + "00000005" + "41" + "00000003";

        private const string PinnedSpeedRaisedHex =
            "0000000B" + "04" + "0002" + "2C" + "00000258" + "45" + "00000258";

        private const string PinnedSwordsmanAtLevelEightyEntersHex =
            "00000000010000076761726E6572000100000000000000020000000B0000000B00035432006302002E2F0100035432000001" +
            "00000200000000000100000100000000000001000001000370F5000422E30000002800E10000000001000000000B01000000" +
            "010000000200080E000000000000000009FA0000000000000000000000000000000000010000000000010000000000000000" +
            "0000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000" +
            "0000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000" +
            "0000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000" +
            "0000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000" +
            "0000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000" +
            "00000000000000000000000000000000001900000800190101000000000000000000000000001C0001000000000000000000" +
            "000000001D000100000000000000000000000000200001000000000000000000000000002100010000000000000000000000" +
            "000023000100000000000000000000000000250001000000000000000000000000002600010000000000000000000000002B" +
            "442C8C0000004A00000000500100000843020000010403000000000400000001050000000006000000FA0700000071080000" +
            "000009000000000A000000010B000000010C000000010D000000000E000000000FEE6B280010917D1A6E11908FE6B2120000" +
            "00001300000000140000000015000002711600000000170000000018000005DC19000000051A000000051B000000051C0000" +
            "00051D000000051E000000051F00000843200000010421000000072200000007230000000524000000A825000000A8260000" +
            "0069270000000F280000001929000000012A000005942B000000002C000001E02D000000002E000000002F00000000300000" +
            "00003100000000320000000533000000053400000005350000000536000000053700000005380000084339000001043A0000" +
            "00073B000000073C000000053D000000A83E000000A83F00000069400000000F410000001942000000014300000594440000" +
            "000045000001E046000000004700000000480000000049000000000000180000012100000000000000012710271000000000" +
            "0001010000000000000000000000000100240002002F00010000000000000000000000000001028100000000000000012710" +
            "2710000000000001010000000000000000000000000100270001002400020000000000000000000000000002000800000000" +
            "000000012710271000000000000101000000000000000000000000010022000E002300120000000000000000000000000003" +
            "01B4000000000000000100000000000000000001010000000000000000000000000000042595000000000000000100000000" +
            "00000000000101000000000000000000000000000005000000060000000700000008000000090000000A0000000B0000000C" +
            "0000000D0000000E0000000F00000010000000110000001200000013000000140000001500000016000000170000FFFF0000" +
            "0000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000" +
            "0000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000" +
            "000000000000000000000B";

        private const string PinnedFairyEntersHex =
            "00000000010000076761726E6572000100000000000000010000000400000004000A4F6273657276657232006302002E2D01" +
            "000A4F627365727665723200000100000100000000000100000100000000000001000001000367E0000440AC00000028005A" +
            "000000000100000000040100000001000000010007D0000000000000000009FA000000000000000000000000000000000001" +
            "0000000000010000000000000000000121000000000000000127102710000000000001010000000001000000000000000001" +
            "00240002002F0001000000000000000000000000000000000000000002810000000000000001271027100000000000010100" +
            "0000000100000000000000000100270001002400020000000000000000000000000000000000000000270F00000000000000" +
            "0000000000000000000000000000000001000000000000000000000000000000000000000000000000000008000000000000" +
            "0001271027100000000000010100000000010000000000000000010022000E00230012000000000000000000000000000000" +
            "00000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000E7000000" +
            "00000000010A5A1388009600F00001010000000001000000000001000001001A0003001C0004001D0001001B0002001E0005" +
            "0000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000" +
            "00000000000014B2000000000000000161A861A8000000000001010000000001000000000000000001001A0000001C000000" +
            "1D0000001B0000001E0000000000000000000000000000000000000000000000000000000000000000000000000000000000" +
            "00000000000000000000000000000000000000000000000000000000000000000000000000ED0100000000001C0000080019" +
            "0001000000000000000000000000001C0101000000000000000000000000001D0001000000000000000000000000001E0001" +
            "000000000000000000000000001F000100000000000000000000000000220001000000000000000000000000002300010000" +
            "00000000000000000000002600010000000000000000000000002BA706170000004A0000000001010000000B020000000603" +
            "000000000400000000050000000006000000040700000000080000000009000000000A000000010B000000010C000000010D" +
            "000000000E000000000F00000000100000000511000000001200000000130000000014000000001500000271160000000017" +
            "0000000018000005DC19000000081A000000091B000000071C000000061D0000000A1E000000051F0000006D200000002621" +
            "0000001A220000001E2300000007240000000C250000000C2600000069270000000F280000000329000000012A0000056C2B" +
            "000000002C000001E02D000000002E000000012F000000003000000000310000000032000000053300000005340000000535" +
            "0000000536000000053700000005380000006D39000000263A0000000C3B0000000C3C000000033D0000000C3E0000000B3F" +
            "00000069400000000F41000000034200000001430000056C440000000045000001E046000000004700000000480000000049" +
            "0000000000001800000000000100ED00000000000000011356138800F000F000010100000000000000000001000001001A00" +
            "00001C0000001D0000001B0000001E000000020000000301B400000000000000010000000000000000000101000000000000" +
            "0000000000000000042595000000000000000100000000000000000101010000000000000000000000000000050000000600" +
            "00000700000008000000090000000A0000000B0000000C0000000D0000000E0000000F000000100000001100000012000000" +
            "13000000140000001500000016000000170000FFFF0000000000000000000000000000000000000000000000000000000000" +
            "0000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000" +
            "00000000000000000000000000000000000000000000000000000000000000000004";

        private const string PinnedFairySwapHex =
            "0000000400000065050000010007D0000000000000000009FA00000000000000000000000000000000000100000000000100" +
            "0000000000000000012100000000000000012710271000000000000101000000000100000000000000000100240002002F00" +
            "0100000000000000000000000000000000000000000281000000000000000127102710000000000001010000000001000000" +
            "00000000000100270001002400020000000000000000000000000000000000000000270F0000000000000000000000000000" +
            "0000000000000000000100000000000000000000000000000000000000000000000000000800000000000000012710271000" +
            "00000000010100000000010000000000000000010022000E0023001200000000000000000000000000000000000000000000" +
            "000000000000000000000000000000000000000000000000000000000000000000000000000000ED00000000000000011356" +
            "138800F000F00001010000000001000000000001000001001A0000001C0000001D0000001B0000001E000000000000000000" +
            "0000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000014" +
            "B2000000000000000161A861A8000000000001010000000001000000000000000001001A0000001C0000001D0000001B0000" +
            "001E000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000" +
            "0000000000000000000000000000000000000000000000000000";

        private const string PinnedFairyRemovedHex =
            "0000000400000067050000010007D0000000000000000009FA00000000000000000000000000000000000100000000000100" +
            "0000000000000000012100000000000000012710271000000000000101000000000100000000000000000100240002002F00" +
            "0100000000000000000000000000000000000000000281000000000000000127102710000000000001010000000001000000" +
            "0000000000010027000100240002000000000000000000000000000000000000000000000000000000000000000000000000" +
            "0000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000" +
            "0000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000" +
            "0000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000" +
            "0000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000" +
            "0000000000000000";

        private const string PinnedT1Member = "0000000C" + "0003" + "543100" + "000100" + "0001";

        private const string PinnedObserver2Member = "00000004" + "000A" + "4F627365727665723200" + "000100" + "0001";

        private const string PinnedPartyJoinHex = "01" + "02" + PinnedT1Member + PinnedObserver2Member;

        private const string PinnedMemberLeavesHex = "02" + "02" + PinnedT1Member + PinnedObserver2Member;

        private const string PinnedKickHex = "06" + "02" + PinnedT1Member + PinnedObserver2Member;

        private const string PinnedLeaderLeavesHex = "02" + "02" + PinnedObserver2Member + PinnedT1Member;

        private const string PinnedObserver2VitalsHex =
            "00000004" + "0000006D" + "0000006D" + "0000001C" + "00000026" + "00000001" +
            "0000010007D0000000000000000009FA00000000000000000000000000000000000100000000000100000000000000000001" +
            "2100000000000000012710271000000000000101000000000100000000000000000100240002002F00010000000000000000" +
            "0000000000000000000000000281000000000000000127102710000000000001010000000001000000000000000001002700" +
            "01002400020000000000000000000000000000000000000000270F0000000000000000000000000000000000000000000000" +
            "0100000000000000000000000000000000000000000000000000000800000000000000012710271000000000000101000000" +
            "00010000000000000000010022000E0023001200000000000000000000000000000000000000000000000000000000000000" +
            "000000000000000000000000000000000000000000000000000000000000E700000000000000010578138800F000F0000101" +
            "0000000001000000000003000001001A0003001C0004001D0001001B0002001E000500000000000000000000000000000000" +
            "0000000000000000000000000000000000000000000000000000000000000000000000000000000014B20000000000000001" +
            "61A861A8000000000001010000000001000000000000000001001A0000001C0000001D0000001B0000001E00000000000000" +
            "0000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000" +
            "0000000000000000000000000000000000";

        private const string PinnedFoodForTheNavyLogHex = "01" + "00CC" + "00";

        private const string PinnedFoodForTheNavyDetailsHex =
            "00CC" + "0012" + "466F6F6420666F7220746865204E61767900"
            + "03" + "00" + "0F7B" + "0005" + "00" + "00" + "0F7C" + "000A" + "00" + "00" + "0C2C" + "000A" + "05"
            + "00" + "00"
            + "00D8"
            + "3C743E4920646F6E2774207468696E6B20796F75206172652063617061626C6520746F206361727279206F757420746865736520"
            + "646966666963756C74207461736B732E205065726861707320796F7520636F756C642068656C70206F757420627920636F6C6C65"
            + "6374696E6720696E6772656469656E747320666F72206F757220666F6F642E3C6E3E3C743E49206E6565642035203C7942756262"
            + "6C6520436C616D204D6561743E2C203130203C7953656120536E61696C204D6561743E20616E64203130203C79456C76656E2046"
            + "72756974733E2E00";

        private const string PinnedNoPermissionHex = "000F" + "4E6F207065726D697369736F6E0A00";

        private const string PinnedLedByT1Hex = "00000004" + "0000000C";

        private const string PinnedLeaderClearedHex = "0000000C" + "00000000";

        private const string PinnedT1EntersHex =
            "00000000010000076761726E6572000100000000000000010000000C0000000C00035431000002002E2D0100035431000001" +
            "00000100000000000100000100000000000001000001000341A7000440890000002800000000000001000000000C01000000" +
            "01000000010007D0000000000000000009FA0000000000000000000000000000000000010000000000010000000000000000" +
            "0010D400000000000000012710271000000000000101000000000100000000000000000100240004002F0001000000000000" +
            "000000000000000000000000000010D600000000000000012710271000000000000101000000000100000000000000000100" +
            "270002002400030000000000000000000000000000000000000000270F000000000000000000000000000000000000000000" +
            "0000010000000000000000000000000000000000000000000000000000090000000000000001271027100000000000010100" +
            "000000010000000000000000010022001D002300210000000000000000000000000000000000000000000000000000000000" +
            "0000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000" +
            "0000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000" +
            "0000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000" +
            "00000000000000000000000000000000000000000000000000000000000000000000001C0000090019000100000000000000" +
            "0000000000001C0101000000000000000000000000001D0001000000000000000000000000001E0001000000000000000000" +
            "000000001F000100000000000000000000000000220001000000000000000000000000002300010000000000000000000000" +
            "000026000100000000000000000000000001DB0101000700000000000027100000300E26090000004A000000000801000000" +
            "CD020000002C0300000000040000000005000000000600000001070000000008000009C409000000000A000000010B000000" +
            "010C000000010D000000000E000000000F000003FC10000007B611000003E812000000001300000000140000000015000002" +
            "711600000000170000000018000005DC190000000F1A000000051B000000051C000000051D000000051E000000051F000000" +
            "CD200000002C2100000037220000003B23000000092400000018250000001A2600000069270000000F280000000329000000" +
            "012A000005942B000000002C000001E02D000000002E000000012F0000000030000000003100000000320000000F33000000" +
            "05340000000535000000053600000005370000000538000000CD390000002C3A0000001A3B0000001A3C000000023D000000" +
            "183E000000183F00000069400000000F410000000342000000014300000594440000000045000001E0460000000047000000" +
            "0048000000004900000000000018000001B50000000000000001000000000000000000010100000000000000000000000000" +
            "000100080000000000000001270A271000000000000101000000000000000000000000010022000E00230012000000000000" +
            "000000000000000201210000000000000001270E2710000000000001010000000000000000000000000100240002002F0001" +
            "0000000000000000000000000003028100000000000000012710271000000000000101000000000000000000000000010027" +
            "0001002400020000000000000000000000000004259500000000000000010000000000000000000101000000000000000000" +
            "00000000000501BC000000000000000100000000000000000001010000000000000000000000000000060000000700000008" +
            "000000090000000A0000000B0000000C0000000D0000000E0000000F00000010000000110000001200000013000000140000" +
            "001500000016000000170000FFFF0201DB000000000000000000000000000000000000000000000000000000000000000000" +
            "0000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000" +
            "00000000000000000000000000000000000000000000000000000C";

        private const string PinnedT1SwordMovedHex =
            "0000000C" + "0000000A" + "06" + "05" + "0000" + "0000" + "0006" + "01B5" + "00000000" + "0000" + "0001" +
            "0000" + "0000" + "0000" + "0000" + "00" + "01" + "01" + "00000000" + "00000000" + "00000000" + "00" + "FFFF";

        private const string PinnedEmptyTemporaryBagHex = "00" + "0020" + "FFFF";

        private const string PinnedObserverMoveInLockedBagHex = "00000002" + "00000001" + "0F" + "0007";

        private const uint PinnedObserverWorldId = 2;

        private const string PinnedObserverVestThrownHex =
            "00000002" + "00000001" + "06" + "04" + "000D" + "0000" + "FFFF";

        private const string PinnedObserverThrowTooFarHex = "00000002" + "00000001" + "0F" + "0008";

        private const string PinnedT1ThreeApplesTakenHex =
            "0000000C" + "00000001" + "06" + "05" + "0006" + "0737" + "00000000" + "0000" + "0003" + "0000" + "0000" +
            "0000" + "0000" + "00" + "01" + "01" + "00000000" + "00000000" + "00000000" + "00" + "FFFF";

        private const string PinnedT1ElvenFruitLeftInTemporaryBag =
            "0001" + "0C2C" + "00000000" + "0000" + "0002" + "0000" + "0000" + "0000" + "0000" + "00" + "01" + "01" +
            "00000000" + "00000000" + "00000000" + "00" + "FFFF";

        private const string PinnedT1TemporaryBagAfterAppleTakeHex =
            "0000000C" + "00000001" + "1C" + "05" + "0000" + "0000" + PinnedT1ElvenFruitLeftInTemporaryBag;

        private const string PinnedT1TemporaryBagAfterTakeIntoFullBagHex =
            "0000000C" + "00000002" + "1C" + "05" + "0000" + "0000" + PinnedT1ElvenFruitLeftInTemporaryBag;

        private const string PinnedT1TakeIntoFullBagHex = "0000000C" + "00000002" + "0F" + "0002";

        private const string PinnedPortalHex =
            "B00028C4" + "03000000" + "000000C1" + "0002B9B6" + "000409F8" + "E269" + "0001" + "02" + "00000000"
            + "B00028C4" + "02" + "0001" + "000100";

        private const string PinnedDroppedAppleHex =
            "B00028D0" + "01000000" + "000000B7" + "0002B9B6" + "000409F8" + "0000" + "0003" + "01" + "B00027CA"
            + "B00028D0" + "02" + "0000" + "000100";

        private const uint PinnedT1WorldId = 12;

        private List<FakeGate> _gates;
        private List<IServerEvent> _delivered;
        private GateSettings _settings;
        private ServerConnection _connection;
        private LogCapture _log;
        private ILogWriter _savedWriter;

        [SetUp]
        public void BuildConnection()
        {
            _gates = [];
            _delivered = [];
            _settings = new GateSettings();
            _connection = new ServerConnection(_settings, OpenGate);
            _log = new LogCapture();
            _savedWriter = Log.Writer;
            Log.Writer = _log;
        }

        [TearDown]
        public void RestoreLog()
        {
            Log.Writer = _savedWriter;
        }

        [Test]
        public void The_target_is_given_at_connect_time()
        {
            _connection.Connect("top.example.com", 1974, false);

            Assert.That(Gate.Host, Is.EqualTo("top.example.com"));
            Assert.That(Gate.Port, Is.EqualTo(1974));
            Assert.That(Gate.IsEncrypted, Is.False);
        }

        [Test]
        public void Nothing_is_delivered_before_the_drain()
        {
            Subscribe<ConnectedEvent>();
            _connection.Connect(Host, Port, true);

            Gate.Listener.OnOpened();

            Assert.That(_delivered, Is.Empty);
        }

        [Test]
        public void An_open_connection_reports_connected_on_the_drain()
        {
            Subscribe<ConnectedEvent>();
            _connection.Connect(Host, Port, true);
            Gate.Listener.OnOpened();

            _connection.Drain();

            Assert.That(_delivered, Has.Count.EqualTo(1).And.All.InstanceOf<ConnectedEvent>());
        }

        [Test]
        public void A_login_the_server_accepts_reports_the_character_names()
        {
            Subscribe<LoginSucceededEvent>();
            _connection.Connect(Host, Port, true);
            Gate.Listener.OnReceived(Opcode.LoginReply, BuildAcceptedReply("Blackbeard", "Anne"));

            _connection.Drain();

            Assert.That(TakeSingle<LoginSucceededEvent>().Characters.Select(character => character.Name),
                Is.EqualTo(new[] { "Blackbeard", "Anne" }));
        }

        [Test]
        public void A_login_the_server_accepts_reports_what_each_character_is()
        {
            Subscribe<LoginSucceededEvent>();
            _connection.Connect(Host, Port, true);
            Gate.Listener.OnReceived(Opcode.LoginReply, Pack(LoginReply.Accepted(
                3,
                [new CharacterSummary("Blackbeard", "Swordsman", 15, 7,
                    new ushort[CharacterSummary.EquipmentSlots])],
                false)));

            _connection.Drain();

            var character = TakeSingle<LoginSucceededEvent>().Characters[0];

            Assert.That(character.Name, Is.EqualTo("Blackbeard"));
            Assert.That(character.Job, Is.EqualTo("Swordsman"));
            Assert.That(character.Level, Is.EqualTo(15));
            Assert.That(character.TypeId, Is.EqualTo(7));
        }

        [Test]
        public void A_login_the_server_accepts_reports_what_each_character_wears()
        {
            Subscribe<LoginSucceededEvent>();
            _connection.Connect(Host, Port, true);
            Gate.Listener.OnReceived(Opcode.LoginReply, Pack(LoginReply.Accepted(
                3,
                [new CharacterSummary("Blackbeard", "Swordsman", 15, 7, BuildEquipmentIds())],
                false)));

            _connection.Drain();

            var look = TakeSingle<LoginSucceededEvent>().Characters[0].Look;

            Assert.That(look.HairId, Is.Zero);
            Assert.That(look.EquipmentIds, Is.EqualTo(BuildEquipmentIds().Select(id => (int)id)));
        }

        [Test]
        public void A_login_the_server_accepts_reports_the_slot_cap_and_the_security_code()
        {
            Subscribe<LoginSucceededEvent>();
            _connection.Connect(Host, Port, true);
            Gate.Listener.OnReceived(Opcode.LoginReply, Pack(LoginReply.Accepted(9, [], true)));

            _connection.Drain();

            var accepted = TakeSingle<LoginSucceededEvent>();

            Assert.That(accepted.Characters, Is.Empty);
            Assert.That(accepted.SlotCap, Is.EqualTo(9));
            Assert.That(accepted.HasSecurityCode, Is.True);
        }

        [Test]
        public void A_login_the_server_rejects_reports_its_code()
        {
            Subscribe<LoginFailedEvent>();
            _connection.Connect(Host, Port, true);
            Gate.Listener.OnReceived(Opcode.LoginReply, BuildRefusedReply(WrongPassword, string.Empty));

            _connection.Drain();

            Assert.That(TakeSingle<LoginFailedEvent>().Code, Is.EqualTo(ServerErrorCode.WrongPassword));
        }

        [Test]
        public void A_rejection_with_an_unknown_code_reports_the_unknown_code()
        {
            Subscribe<LoginFailedEvent>();
            _connection.Connect(Host, Port, true);
            Gate.Listener.OnReceived(Opcode.LoginReply, BuildRefusedReply(UnknownFailure, "Come back tomorrow"));

            _connection.Drain();

            Assert.That(TakeSingle<LoginFailedEvent>().Code, Is.EqualTo(ServerErrorCode.Unknown));
        }

        [Test]
        public void A_login_is_sent_as_the_login_packet_with_the_client_version()
        {
            _connection.Connect(Host, Port, true);

            _connection.Send(new LogInCommand(Account, Password));

            var sent = Gate.Sent.Single();
            var request = LoginRequest.Read(new PacketReader(sent.Payload));
            Assert.That(sent.Opcode, Is.EqualTo(Opcode.Login));
            Assert.That(request.Account, Is.EqualTo(Account));
            Assert.That(request.Digest, Is.EqualTo(PasswordDigest.Hex(Password)));
            Assert.That(request.ClientVersion, Is.EqualTo(_settings.ClientVersion));
        }

        [Test]
        public void A_begin_play_is_sent_as_the_begin_play_packet_with_the_character_index()
        {
            _connection.Connect(Host, Port, true);

            _connection.Send(new BeginPlayCommand(1));

            var sent = Gate.Sent.Single();
            Assert.That(sent.Opcode, Is.EqualTo(Opcode.BeginPlay));
            Assert.That(BeginPlayRequest.Read(new PacketReader(sent.Payload)).CharacterIndex, Is.EqualTo(1));
        }

        [Test]
        public void A_begin_play_the_server_refuses_reports_its_code()
        {
            Subscribe<BeginPlayFailedEvent>();
            _connection.Connect(Host, Port, true);
            Gate.Listener.OnReceived(Opcode.BeginPlayReply, Pack(packet => new BeginPlayReply(InvalidCharacter).Write(packet)));

            _connection.Drain();

            Assert.That(TakeSingle<BeginPlayFailedEvent>().Code, Is.EqualTo(ServerErrorCode.InvalidCharacter));
        }

        [Test]
        public void A_create_security_code_is_sent_as_the_create_second_password_packet_with_the_code()
        {
            _connection.Connect(Host, Port, true);

            _connection.Send(new CreateSecurityCodeCommand("12345678"));

            var sent = Gate.Sent.Single();
            Assert.That(sent.Opcode, Is.EqualTo(Opcode.CreateSecondPassword));
            Assert.That(CreateSecondPasswordRequest.Read(new PacketReader(sent.Payload)).Code, Is.EqualTo("12345678"));
        }

        [Test]
        public void A_create_security_code_the_server_accepts_reports_the_code_created()
        {
            Subscribe<SecurityCodeCreatedEvent>();
            _connection.Connect(Host, Port, true);
            ReceiveCreateSecondPasswordReply(0);

            _connection.Drain();

            Assert.That(_delivered.Single(), Is.InstanceOf<SecurityCodeCreatedEvent>());
        }

        [TestCase(WrongSecurityCode, ServerErrorCode.WrongSecurityCode)]
        [TestCase(ServerBusy, ServerErrorCode.ServerBusy)]
        [TestCase(UnknownFailure, ServerErrorCode.Unknown)]
        public void A_create_security_code_the_server_refuses_reports_its_code(int code,
            ServerErrorCode errorCode)
        {
            Subscribe<CreateSecurityCodeFailedEvent>();
            _connection.Connect(Host, Port, true);
            ReceiveCreateSecondPasswordReply((ushort)code);

            _connection.Drain();

            var failed = TakeSingle<CreateSecurityCodeFailedEvent>();
            Assert.That(failed.Code, Is.EqualTo(errorCode));
        }

        [Test]
        public void A_change_security_code_is_sent_as_the_change_second_password_packet_with_both_codes()
        {
            _connection.Connect(Host, Port, true);

            _connection.Send(new ChangeSecurityCodeCommand("12345678", "876543210"));

            var sent = Gate.Sent.Single();
            var request = ChangeSecondPasswordRequest.Read(new PacketReader(sent.Payload));
            Assert.That(sent.Opcode, Is.EqualTo(Opcode.ChangeSecondPassword));
            Assert.That(request.OldCode, Is.EqualTo("12345678"));
            Assert.That(request.NewCode, Is.EqualTo("876543210"));
        }

        [Test]
        public void A_change_security_code_the_server_accepts_reports_the_code_changed()
        {
            Subscribe<SecurityCodeChangedEvent>();
            _connection.Connect(Host, Port, true);
            ReceiveChangeSecondPasswordReply(0);

            _connection.Drain();

            Assert.That(_delivered.Single(), Is.InstanceOf<SecurityCodeChangedEvent>());
        }

        [TestCase(WrongSecurityCode, ServerErrorCode.WrongSecurityCode)]
        [TestCase(ServerBusy, ServerErrorCode.ServerBusy)]
        [TestCase(UnknownFailure, ServerErrorCode.Unknown)]
        public void A_change_security_code_the_server_refuses_reports_its_code(int code,
            ServerErrorCode errorCode)
        {
            Subscribe<ChangeSecurityCodeFailedEvent>();
            _connection.Connect(Host, Port, true);
            ReceiveChangeSecondPasswordReply((ushort)code);

            _connection.Drain();

            var failed = TakeSingle<ChangeSecurityCodeFailedEvent>();
            Assert.That(failed.Code, Is.EqualTo(errorCode));
        }

        [Test]
        public void A_create_character_is_sent_as_the_new_character_packet_with_the_name_city_and_look()
        {
            _connection.Connect(Host, Port, true);

            _connection.Send(new CreateCharacterCommand("Kestrel", "Argent City", 1, 2003, 2556));

            var sent = Gate.Sent.Single();
            var request = CreateCharacterRequest.Read(new PacketReader(sent.Payload));
            Assert.That(sent.Opcode, Is.EqualTo(Opcode.CreateCharacter));
            Assert.That(request.CharacterName, Is.EqualTo("Kestrel"));
            Assert.That(request.Birthplace, Is.EqualTo("Argent City"));
            Assert.That(request.TypeId, Is.EqualTo(1));
            Assert.That(request.HairId, Is.EqualTo(2003));
            Assert.That(request.FaceId, Is.EqualTo(2556));
        }

        [Test]
        public void A_create_character_the_server_accepts_reports_the_character_created()
        {
            Subscribe<CharacterCreatedEvent>();
            _connection.Connect(Host, Port, true);
            Gate.Listener.OnReceived(Opcode.CreateCharacterReply,
                Pack(packet => new CreateCharacterReply(0).Write(packet)));

            _connection.Drain();

            Assert.That(_delivered.Single(), Is.InstanceOf<CharacterCreatedEvent>());
        }

        [TestCase(526, ServerErrorCode.CharacterNameTaken)]
        [TestCase(525, ServerErrorCode.TooManyCharacters)]
        [TestCase(2, ServerErrorCode.NotSelectingCharacter)]
        [TestCase(UnknownFailure, ServerErrorCode.Unknown)]
        public void A_create_character_the_server_refuses_reports_its_code(int code, ServerErrorCode errorCode)
        {
            Subscribe<CreateCharacterFailedEvent>();
            _connection.Connect(Host, Port, true);
            Gate.Listener.OnReceived(Opcode.CreateCharacterReply,
                Pack(packet => new CreateCharacterReply((ushort)code).Write(packet)));

            _connection.Drain();

            Assert.That(TakeSingle<CreateCharacterFailedEvent>().Code, Is.EqualTo(errorCode));
        }

        [Test]
        public void A_delete_character_is_sent_as_the_delete_character_packet_with_the_index_and_the_code()
        {
            _connection.Connect(Host, Port, true);

            _connection.Send(new DeleteCharacterCommand(2, "12345678"));

            var sent = Gate.Sent.Single();
            var request = DeleteCharacterRequest.Read(new PacketReader(sent.Payload));
            Assert.That(sent.Opcode, Is.EqualTo(Opcode.DeleteCharacter));
            Assert.That(request.CharacterIndex, Is.EqualTo(2));
            Assert.That(request.Code, Is.EqualTo("12345678"));
        }

        [Test]
        public void A_delete_character_the_server_accepts_reports_the_character_deleted()
        {
            Subscribe<CharacterDeletedEvent>();
            _connection.Connect(Host, Port, true);
            ReceiveDeleteCharacterReply(0);

            _connection.Drain();

            Assert.That(_delivered.Single(), Is.InstanceOf<CharacterDeletedEvent>());
        }

        [TestCase(WrongSecurityCode, ServerErrorCode.WrongSecurityCode)]
        [TestCase(GuildLeader, ServerErrorCode.GuildLeader)]
        [TestCase(CharacterOnline, ServerErrorCode.CharacterOnline)]
        [TestCase(ServerBusy, ServerErrorCode.ServerBusy)]
        [TestCase(UnknownFailure, ServerErrorCode.Unknown)]
        public void A_delete_character_the_server_refuses_reports_its_code(int code,
            ServerErrorCode errorCode)
        {
            Subscribe<DeleteCharacterFailedEvent>();
            _connection.Connect(Host, Port, true);
            ReceiveDeleteCharacterReply((ushort)code);

            _connection.Drain();

            var failed = TakeSingle<DeleteCharacterFailedEvent>();
            Assert.That(failed.Code, Is.EqualTo(errorCode));
        }

        [Test]
        public void An_enter_map_reply_reports_the_map_and_the_character_standing_on_it()
        {
            Subscribe<MapEnteredEvent>();
            _connection.Connect(Host, Port, true);
            Gate.Listener.OnReceived(Opcode.EnterMap, Pack(packet => BuildEnterMapReply().Write(packet)));

            _connection.Drain();

            var entered = TakeSingle<MapEnteredEvent>();
            Assert.That(entered.MapName, Is.EqualTo("garner"));
            Assert.That(entered.Character.WorldId, Is.EqualTo(1));
            Assert.That(entered.Character.ControlType, Is.EqualTo(CharacterControlType.Player));
            Assert.That(entered.Character.TypeId, Is.EqualTo(4), "the character table id, not the look's type");
            Assert.That(entered.Character.Name, Is.EqualTo("Blackbeard"));
            Assert.That(entered.Character.Position, Is.EqualTo(new Vector2(1902.61f, 2848.80f)));
            Assert.That(entered.Character.Angle, Is.EqualTo(359));
            Assert.That(entered.Character.LifeState, Is.EqualTo(CharacterLifeState.Idle));
            Assert.That(entered.Character.TeamLeaderId, Is.EqualTo(9));
            Assert.That(entered.Character.GuildId, Is.EqualTo(12));
            Assert.That(entered.Character.GuildName, Is.EqualTo("Crew"));
            Assert.That(entered.Character.GuildMotto, Is.EqualTo("Yarr"));
            Assert.That(entered.Character.GuildPermission, Is.EqualTo(2));
            Assert.That(entered.Character.Level, Is.EqualTo(15));
            Assert.That(entered.Character.Hp, Is.EqualTo(120));
            Assert.That(entered.Character.MaxHp, Is.EqualTo(300));
        }

        [TestCase(EnteredAtEdge, EnterType.Edge)]
        [TestCase(EnteredByCarry, EnterType.Carry)]
        public void An_enter_map_reply_reports_how_the_character_entered_the_map(byte enterType, EnterType expected)
        {
            Subscribe<MapEnteredEvent>();
            _connection.Connect(Host, Port, true);
            Gate.Listener.OnReceived(Opcode.EnterMap, Pack(packet => BuildEnterMapReply(enterType).Write(packet)));

            _connection.Drain();

            Assert.That(TakeSingle<MapEnteredEvent>().EnterType, Is.EqualTo(expected));
        }

        [TestCase(true)]
        [TestCase(false)]
        public void An_enter_map_reply_reports_the_party_flag_of_the_map(bool canTeam)
        {
            Subscribe<MapEnteredEvent>();
            _connection.Connect(Host, Port, true);
            Gate.Listener.OnReceived(Opcode.EnterMap,
                Pack(packet => BuildEnterMapReply(canTeam: canTeam).Write(packet)));

            _connection.Drain();

            Assert.That(TakeSingle<MapEnteredEvent>().CanParty, Is.EqualTo(canTeam));
        }

        [Test]
        public void A_second_enter_map_reply_after_the_first_entry_reports_the_new_map()
        {
            Subscribe<MapEnteredEvent>();
            _connection.Connect(Host, Port, true);
            Gate.Listener.OnReceived(Opcode.EnterMap, Pack(packet => BuildEnterMapReply().Write(packet)));
            _connection.Drain();
            _delivered.Clear();
            Gate.Listener.OnReceived(Opcode.EnterMap,
                Pack(packet => BuildEnterMapReply(EnteredAtEdge, mapName: "magicsea").Write(packet)));

            _connection.Drain();

            var entered = TakeSingle<MapEnteredEvent>();
            Assert.That(entered.MapName, Is.EqualTo("magicsea"));
            Assert.That(entered.EnterType, Is.EqualTo(EnterType.Edge));
            Assert.That(entered.Character.WorldId, Is.EqualTo(1));
        }

        [Test]
        public void An_enter_map_reply_reports_the_move_speed_in_meters_per_second()
        {
            Subscribe<MapEnteredEvent>();
            _connection.Connect(Host, Port, true);
            Gate.Listener.OnReceived(Opcode.EnterMap, Pack(packet => BuildEnterMapReply().Write(packet)));

            _connection.Drain();

            Assert.That(TakeSingle<MapEnteredEvent>().Character.MoveSpeed, Is.EqualTo(4.8f), "480 cm/s in the packet");
        }

        [Test]
        public void An_enter_map_reply_reports_the_attack_time_of_the_character()
        {
            Subscribe<MapEnteredEvent>();
            _connection.Connect(Host, Port, true);
            Gate.Listener.OnReceived(Opcode.EnterMap, Pack(packet => BuildEnterMapReply().Write(packet)));

            _connection.Drain();

            Assert.That(TakeSingle<MapEnteredEvent>().Character.AttackTime,
                Is.EqualTo(TimeSpan.FromMilliseconds(1800)), "1800 ms in the packet");
        }

        [Test]
        public void An_enter_map_reply_reports_the_sp_the_job_and_the_experience_of_the_character()
        {
            Subscribe<MapEnteredEvent>();
            _connection.Connect(Host, Port, true);
            Gate.Listener.OnReceived(Opcode.EnterMap, Unhex(PinnedSwordsmanAtLevelEightyEntersHex));

            _connection.Drain();

            var character = TakeSingle<MapEnteredEvent>().Character;
            Assert.That(character.Level, Is.EqualTo(80));
            Assert.That(character.Hp, Is.EqualTo(2115));
            Assert.That(character.MaxHp, Is.EqualTo(2115));
            Assert.That(character.Sp, Is.EqualTo(260));
            Assert.That(character.MaxSp, Is.EqualTo(260));
            Assert.That(character.Job, Is.EqualTo(1), "Swordsman");
            Assert.That(character.Experience, Is.EqualTo(4_000_000_000));
            Assert.That(character.LevelThreshold, Is.EqualTo(2_425_349_810), "level 80 in the level table");
            Assert.That(character.NextLevelThreshold, Is.EqualTo(2_440_895_086), "level 81 in the level table");
        }

        [Test]
        public void A_kitbag_action_the_server_sent_after_a_move_reports_the_emptied_and_the_filled_slot()
        {
            Subscribe<BagChangedEvent>();
            _connection.Connect(Host, Port, true);
            Gate.Listener.OnReceived(Opcode.NotiAction, Unhex(PinnedT1SwordMovedHex));

            _connection.Drain();

            var changed = TakeSingle<BagChangedEvent>();
            Assert.That(changed.WorldId, Is.EqualTo(PinnedT1WorldId));
            Assert.That(changed.Sync.Capacity, Is.Null);
            Assert.That(changed.Sync.Type, Is.EqualTo(BagSyncType.Switch));
            Assert.That(changed.Sync.Slots.Select(SummarizeSlot),
                Is.EqualTo(new (int, int?, int?)[] { (0, null, null), (6, 437, 1) }),
                "item 437 moved from the first slot to the seventh");
        }

        [Test]
        public void A_kitbag_action_the_server_sent_after_a_throw_reports_the_emptied_slot()
        {
            Subscribe<BagChangedEvent>();
            _connection.Connect(Host, Port, true);
            Gate.Listener.OnReceived(Opcode.NotiAction, Unhex(PinnedObserverVestThrownHex));

            _connection.Drain();

            var changed = TakeSingle<BagChangedEvent>();
            Assert.That(changed.WorldId, Is.EqualTo(PinnedObserverWorldId));
            Assert.That(changed.Sync.Type, Is.EqualTo(BagSyncType.Throw));
            Assert.That(changed.Sync.Slots.Select(SummarizeSlot),
                Is.EqualTo(new (int, int?, int?)[] { (13, null, null) }), "the vest left the fourteenth slot");
        }

        [Test]
        public void An_enter_map_reply_the_server_sent_reports_the_whole_bag_with_its_capacity_and_the_gold()
        {
            Subscribe<MapEnteredEvent>();
            _connection.Connect(Host, Port, true);
            Gate.Listener.OnReceived(Opcode.EnterMap, Unhex(PinnedT1EntersHex));

            _connection.Drain();

            var entered = TakeSingle<MapEnteredEvent>();
            Assert.That(entered.Bag.Capacity, Is.EqualTo(24));
            Assert.That(entered.Bag.Type, Is.EqualTo(BagSyncType.Initial));
            Assert.That(entered.Bag.Slots.Select(slot => slot.Index), Is.EqualTo(Enumerable.Range(0, 24)));
            Assert.That(entered.Bag.Slots.Select(slot => slot.Item?.ItemId).Take(7),
                Is.EqualTo(new int?[] { 437, 8, 289, 641, 9621, 444, null }));
            Assert.That(entered.Bag.Slots.Skip(6).Select(slot => slot.Item), Is.All.Null);
            Assert.That(entered.Character.Gold, Is.EqualTo(2_500));
        }

        [Test]
        public void An_enter_map_reply_the_server_sent_reports_the_item_in_each_equipment_slot()
        {
            Subscribe<MapEnteredEvent>();
            _connection.Connect(Host, Port, true);
            Gate.Listener.OnReceived(Opcode.EnterMap, Unhex(PinnedT1EntersHex));

            _connection.Drain();

            var equipment = TakeSingle<MapEnteredEvent>().Equipment;
            Assert.That(equipment, Has.Count.EqualTo(34));
            Assert.That(equipment[(int)EquipmentSlot.Face]!.ItemId, Is.EqualTo(2554));
            Assert.That(equipment[(int)EquipmentSlot.Body]!.ItemId, Is.EqualTo(4308));
            Assert.That(equipment[(int)EquipmentSlot.Shoes]!.ItemId, Is.EqualTo(4310));
            Assert.That(equipment[(int)EquipmentSlot.RightHand]!.ItemId, Is.EqualTo(9));
            Assert.That(equipment[(int)EquipmentSlot.RightHand]!.MaxDurability, Is.EqualTo(200));
            Assert.That(equipment[(int)EquipmentSlot.LeftHand], Is.Null,
                "the server marks the left hand with item 9999, which is not an item");
            Assert.That(equipment.Count(item => item != null), Is.EqualTo(4));
        }

        [Test]
        public void A_temporary_kitbag_sync_reply_the_server_sent_reports_an_empty_temporary_bag_of_32_slots()
        {
            Subscribe<TemporaryBagChangedEvent>();
            _connection.Connect(Host, Port, true);
            Gate.Listener.OnReceived(Opcode.TemporaryKitbagSyncReply, Unhex(PinnedEmptyTemporaryBagHex));

            _connection.Drain();

            var sync = TakeSingle<TemporaryBagChangedEvent>().Sync;
            Assert.That(sync.Capacity, Is.EqualTo(32));
            Assert.That(sync.Slots, Is.Empty);
        }

        [Test]
        public void A_kitbag_action_reports_each_changed_slot_of_the_bag_and_no_capacity()
        {
            Subscribe<BagChangedEvent>();
            _connection.Connect(Host, Port, true);
            ReceiveKitbag(new KitbagSync(KitbagSwitch, 0,
                new[] { new KitbagSlot(0, BuildSwordGrid()), new KitbagSlot(5, ItemGrid.Empty) }));

            _connection.Drain();

            var changed = TakeSingle<BagChangedEvent>();
            Assert.That(changed.WorldId, Is.EqualTo(CrabWorldId));
            Assert.That(changed.Sync.Capacity, Is.Null);
            Assert.That(changed.Sync.Slots.Select(slot => slot.Index), Is.EqualTo(new[] { 0, 5 }));
            Assert.That(changed.Sync.Slots[1].Item, Is.Null, "an emptied slot");
        }

        [Test]
        public void A_kitbag_action_reports_what_an_occupied_slot_holds()
        {
            Subscribe<BagChangedEvent>();
            _connection.Connect(Host, Port, true);
            ReceiveKitbag(new KitbagSync(KitbagSwitch, 0, new[] { new KitbagSlot(3, BuildSwordGrid()) }));

            _connection.Drain();

            var item = TakeSingle<BagChangedEvent>().Sync.Slots.Single().Item!;
            Assert.That(item.ItemId, Is.EqualTo(Sword));
            Assert.That(item.IsLocked, Is.True, "a lock value that is not 0 locks the item");
            Assert.That(item.NeedLevel, Is.EqualTo(10));
            Assert.That(item.Count, Is.EqualTo(1));
            Assert.That((item.Durability, item.MaxDurability), Is.EqualTo((180, 200)), "the server sends 1/50 of a point");
            Assert.That((item.RawDurability, item.RawMaxDurability), Is.EqualTo((9_000, 10_000)),
                "a blueprint keeps its level and its Fairy Coins here");
            Assert.That((item.Energy, item.MaxEnergy), Is.EqualTo((120, 3_450)));
            Assert.That(item.ForgeLevel, Is.EqualTo(2));
            Assert.That(item.IsValid, Is.True);
            Assert.That(item.IsTradable, Is.False);
            Assert.That(item.Expiration, Is.EqualTo(1_800_000_000));
            Assert.That(item.ForgeParameter, Is.EqualTo(123_456));
            Assert.That(item.InstanceParameter, Is.EqualTo(7));
        }

        [Test]
        public void An_item_with_a_lock_value_of_0_reports_it_is_not_locked()
        {
            Subscribe<BagChangedEvent>();
            _connection.Connect(Host, Port, true);
            ReceiveKitbag(new KitbagSync(KitbagSwitch, 0, new[] { new KitbagSlot(3, BuildSwordGrid(lockValue: 0)) }));

            _connection.Drain();

            Assert.That(TakeSingle<BagChangedEvent>().Sync.Slots.Single().Item!.IsLocked, Is.False);
        }

        [Test]
        public void An_item_reports_its_instance_attributes_as_the_stats_they_raise()
        {
            Subscribe<BagChangedEvent>();
            _connection.Connect(Host, Port, true);
            var attributes = new[]
            {
                new ItemInstanceAttribute(26, 3),
                new ItemInstanceAttribute(28, 4),
                new ItemInstanceAttribute(0, 0),
                new ItemInstanceAttribute(47, 5),
                new ItemInstanceAttribute(181, 9)
            };
            ReceiveKitbag(new KitbagSync(KitbagSwitch, 0,
                new[] { new KitbagSlot(0, BuildSwordGrid(attributes)) }));

            _connection.Drain();

            Assert.That(TakeSingle<BagChangedEvent>().Sync.Slots.Single().Item!.InstanceStats,
                Is.EqualTo(new Dictionary<CharacterStat, float>
                {
                    [CharacterStat.Strength] = 3,
                    [CharacterStat.Accuracy] = 4,
                    [CharacterStat.PhysicalResist] = 5
                }),
                "item attributes 26, 28 and 47 raise strength, accuracy and physical resist; 181 is no stat");
        }

        [Test]
        public void An_item_reports_its_range_and_move_speed_in_metres_and_its_chances_as_fractions()
        {
            Subscribe<BagChangedEvent>();
            _connection.Connect(Host, Port, true);
            var attributes = new[]
            {
                new ItemInstanceAttribute(33, 150),
                new ItemInstanceAttribute(41, 5),
                new ItemInstanceAttribute(42, 2),
                new ItemInstanceAttribute(45, 40),
                new ItemInstanceAttribute(0, 0)
            };
            ReceiveKitbag(new KitbagSync(KitbagSwitch, 0,
                new[] { new KitbagSlot(0, BuildSwordGrid(attributes)) }));

            _connection.Drain();

            Assert.That(TakeSingle<BagChangedEvent>().Sync.Slots.Single().Item!.InstanceStats,
                Is.EqualTo(new Dictionary<CharacterStat, float>
                {
                    [CharacterStat.AttackRange] = 1.5f,
                    [CharacterStat.CriticalChance] = 0.05f,
                    [CharacterStat.DropChanceBonus] = 0.02f,
                    [CharacterStat.MoveSpeed] = 0.4f
                }),
                "the server sends range and move speed in centimetres and chances in percent points");
        }

        [Test]
        public void An_item_without_instance_attributes_reports_no_stats()
        {
            Subscribe<BagChangedEvent>();
            _connection.Connect(Host, Port, true);
            ReceiveKitbag(new KitbagSync(KitbagSwitch, 0, new[] { new KitbagSlot(0, BuildSwordGrid()) }));

            _connection.Drain();

            Assert.That(TakeSingle<BagChangedEvent>().Sync.Slots.Single().Item!.InstanceStats, Is.Empty);
        }

        [Test]
        public void A_kitbag_init_action_reports_the_capacity_of_the_bag()
        {
            Subscribe<BagChangedEvent>();
            _connection.Connect(Host, Port, true);
            ReceiveKitbag(new KitbagSync(KitbagInit, 24, new[] { new KitbagSlot(0, BuildSwordGrid()) }));

            _connection.Drain();

            Assert.That(TakeSingle<BagChangedEvent>().Sync.Capacity, Is.EqualTo(24));
        }

        [Test]
        public void A_kitbag_capacity_sync_reports_the_new_capacity_of_the_bag()
        {
            Subscribe<BagCapacityChangedEvent>();
            _connection.Connect(Host, Port, true);
            Gate.Listener.OnReceived(Opcode.KitbagCapacity,
                Pack(packet => new KitbagCapacitySync(PinnedT1WorldId, 28).Write(packet)));

            _connection.Drain();

            var changed = TakeSingle<BagCapacityChangedEvent>();
            Assert.That(changed.WorldId, Is.EqualTo(PinnedT1WorldId));
            Assert.That(changed.Capacity, Is.EqualTo(28));
        }

        [Test]
        public void A_temporary_kitbag_action_reports_each_changed_slot_of_the_temporary_bag()
        {
            Subscribe<TemporaryBagChangedEvent>();
            _connection.Connect(Host, Port, true);
            var kitbag = new KitbagSync(KitbagSwitch, 0,
                new[] { new KitbagSlot(2, ItemGrid.Empty), new KitbagSlot(4, BuildSwordGrid()) });
            Gate.Listener.OnReceived(Opcode.NotiAction,
                Pack(packet => new TemporaryKitbagNotice(CrabWorldId, 42, kitbag).Write(packet)));

            _connection.Drain();

            var sync = TakeSingle<TemporaryBagChangedEvent>().Sync;
            Assert.That(sync.Capacity, Is.Null);
            Assert.That(sync.Slots.Select(slot => slot.Index), Is.EqualTo(new[] { 2, 4 }));
            Assert.That(sync.Slots.Select(slot => slot.Item?.ItemId), Is.EqualTo(new int?[] { null, Sword }));
        }

        [Test]
        public void A_temporary_bag_sync_is_sent_as_the_temporary_kitbag_sync_packet_with_no_body()
        {
            _connection.Connect(Host, Port, true);

            _connection.Send(new SyncTemporaryBagCommand());

            var sent = Gate.Sent.Single();
            Assert.That(sent.Opcode, Is.EqualTo(Opcode.TemporaryKitbagSync));
            Assert.That(sent.Payload, Is.Empty);
        }

        [Test]
        public void A_temporary_kitbag_sync_reply_reports_the_capacity_and_the_slots_of_the_temporary_bag()
        {
            Subscribe<TemporaryBagChangedEvent>();
            _connection.Connect(Host, Port, true);
            var kitbag = new KitbagSync(KitbagInit, 16, new[] { new KitbagSlot(0, BuildSwordGrid()) });
            Gate.Listener.OnReceived(Opcode.TemporaryKitbagSyncReply,
                Pack(packet => new TemporaryKitbagSyncReply(kitbag).Write(packet)));

            _connection.Drain();

            var sync = TakeSingle<TemporaryBagChangedEvent>().Sync;
            Assert.That(sync.Capacity, Is.EqualTo(16));
            Assert.That(sync.Slots.Single().Item!.ItemId, Is.EqualTo(Sword));
        }

        [Test]
        public void A_bag_lock_is_sent_as_the_kitbag_lock_packet_with_no_body()
        {
            _connection.Connect(Host, Port, true);

            _connection.Send(new LockBagCommand());

            var sent = Gate.Sent.Single();
            Assert.That(sent.Opcode, Is.EqualTo(Opcode.KitbagLock));
            Assert.That(sent.Payload, Is.Empty);
        }

        [Test]
        public void A_bag_unlock_is_sent_as_the_kitbag_unlock_packet_with_the_security_code()
        {
            _connection.Connect(Host, Port, true);

            _connection.Send(new UnlockBagCommand("12345678"));

            var sent = Gate.Sent.Single();
            Assert.That(sent.Opcode, Is.EqualTo(Opcode.KitbagUnlock));
            Assert.That(KitbagUnlockRequest.Read(new PacketReader(sent.Payload)).Code, Is.EqualTo("12345678"));
        }

        [Test]
        public void A_bag_item_move_is_sent_as_a_begin_action_item_move_of_the_whole_stack()
        {
            _connection.Connect(Host, Port, true);

            _connection.Send(new MoveBagItemCommand(PinnedT1WorldId, 0, 20, 6));

            var sent = Gate.Sent.Single();
            var request = BeginActionRequest.Read(new PacketReader(sent.Payload));
            Assert.That(sent.Opcode, Is.EqualTo(Opcode.BeginAction));
            Assert.That(request.WorldId, Is.EqualTo(PinnedT1WorldId));
            Assert.That(request.ActionType, Is.EqualTo(ItemMoveRequest.Action));
            var move = (ItemMoveRequest)request;
            Assert.That((move.SourceGridId, move.Count, move.TargetGridId), Is.EqualTo(((short)0, (short)20, (short)6)));
        }

        [Test]
        public void A_bag_item_split_is_sent_as_an_item_move_of_part_of_the_stack()
        {
            _connection.Connect(Host, Port, true);

            _connection.Send(new MoveBagItemCommand(PinnedT1WorldId, 3, 7, 4));

            var move = (ItemMoveRequest)BeginActionRequest.Read(new PacketReader(Gate.Sent.Single().Payload));
            Assert.That((move.SourceGridId, move.Count, move.TargetGridId), Is.EqualTo(((short)3, (short)7, (short)4)));
        }

        [Test]
        public void A_temporary_bag_item_take_is_sent_as_a_begin_action_temporary_item_drag_to_the_bag_slot()
        {
            _connection.Connect(Host, Port, true);

            _connection.Send(new TakeTemporaryBagItemCommand(PinnedT1WorldId, 2, 5, 7));

            var sent = Gate.Sent.Single();
            var request = BeginActionRequest.Read(new PacketReader(sent.Payload));
            Assert.That(sent.Opcode, Is.EqualTo(Opcode.BeginAction));
            Assert.That(request.WorldId, Is.EqualTo(PinnedT1WorldId));
            Assert.That(request.ActionType, Is.EqualTo(TemporaryKitbagDragRequest.Action));
            var drag = (TemporaryKitbagDragRequest)request;
            Assert.That((drag.SourceGridId, drag.Count, drag.TargetGridId), Is.EqualTo(((short)2, (short)5, (short)7)));
        }

        [Test]
        public void A_temporary_bag_item_take_with_no_bag_slot_lets_the_server_pick_the_first_free_slot()
        {
            _connection.Connect(Host, Port, true);

            _connection.Send(new TakeTemporaryBagItemCommand(PinnedT1WorldId, 2, 5, null));

            var drag = (TemporaryKitbagDragRequest)BeginActionRequest.Read(new PacketReader(Gate.Sent.Single().Payload));
            Assert.That(drag.TargetGridId, Is.EqualTo(TemporaryKitbagDragRequest.FirstFreeGridId));
        }

        [Test]
        public void A_temporary_bag_item_split_is_sent_as_a_temporary_item_drag_of_part_of_the_stack()
        {
            _connection.Connect(Host, Port, true);

            _connection.Send(new TakeTemporaryBagItemCommand(PinnedT1WorldId, 3, 2, 8));

            var drag = (TemporaryKitbagDragRequest)BeginActionRequest.Read(new PacketReader(Gate.Sent.Single().Payload));
            Assert.That((drag.SourceGridId, drag.Count, drag.TargetGridId), Is.EqualTo(((short)3, (short)2, (short)8)));
        }

        [Test]
        public void A_temporary_bag_item_take_the_server_accepted_reports_the_filled_bag_slot_and_the_emptied_temporary_slot()
        {
            Subscribe<BagChangedEvent>();
            Subscribe<TemporaryBagChangedEvent>();
            _connection.Connect(Host, Port, true);
            Gate.Listener.OnReceived(Opcode.NotiAction, Unhex(PinnedT1ThreeApplesTakenHex));
            Gate.Listener.OnReceived(Opcode.NotiAction, Unhex(PinnedT1TemporaryBagAfterAppleTakeHex));

            _connection.Drain();

            Assert.That(_delivered, Has.Count.EqualTo(2));
            Assert.That(((BagChangedEvent)_delivered[0]).Sync.Slots.Select(SummarizeSlot),
                Is.EqualTo(new (int, int?, int?)[] { (6, 1847, 3) }), "three apples in the seventh slot");
            Assert.That(((TemporaryBagChangedEvent)_delivered[1]).Sync.Slots.Select(SummarizeSlot),
                Is.EqualTo(new (int, int?, int?)[] { (0, null, null), (1, 3116, 2) }));
        }

        [Test]
        public void A_temporary_bag_item_take_into_a_full_bag_reports_the_bag_full_and_the_item_back_in_its_slot()
        {
            Subscribe<TemporaryBagChangedEvent>();
            Subscribe<ItemActionFailedEvent>();
            _connection.Connect(Host, Port, true);
            Gate.Listener.OnReceived(Opcode.NotiAction, Unhex(PinnedT1TemporaryBagAfterTakeIntoFullBagHex));
            Gate.Listener.OnReceived(Opcode.NotiAction, Unhex(PinnedT1TakeIntoFullBagHex));

            _connection.Drain();

            Assert.That(_delivered, Has.Count.EqualTo(2));
            Assert.That(((TemporaryBagChangedEvent)_delivered[0]).Sync.Slots.Select(SummarizeSlot),
                Is.EqualTo(new (int, int?, int?)[] { (0, null, null), (1, 3116, 2) }));
            Assert.That(((ItemActionFailedEvent)_delivered[1]).Failure, Is.EqualTo(ItemActionFailure.BagFull));
        }

        [Test]
        public void A_bank_action_of_an_init_reports_the_capacity_and_the_items_of_the_bank()
        {
            Subscribe<BankChangedEvent>();
            _connection.Connect(Host, Port, true);
            ReceiveBank(new KitbagSync(KitbagInit, 48,
                new[] { new KitbagSlot(0, BuildSwordGrid()), new KitbagSlot(1, ItemGrid.Empty) }));

            _connection.Drain();

            var sync = TakeSingle<BankChangedEvent>().Sync;
            Assert.That(sync.Type, Is.EqualTo(BagSyncType.Initial));
            Assert.That(sync.Capacity, Is.EqualTo(48));
            Assert.That(sync.Slots.Select(slot => slot.Item?.ItemId), Is.EqualTo(new int?[] { Sword, null }));
        }

        [Test]
        public void A_bank_action_after_a_move_reports_the_changed_slots_and_no_capacity()
        {
            Subscribe<BankChangedEvent>();
            _connection.Connect(Host, Port, true);
            ReceiveBank(new KitbagSync((byte)BagSyncType.Bank, 0, new[] { new KitbagSlot(7, ItemGrid.Empty) }));

            _connection.Drain();

            var sync = TakeSingle<BankChangedEvent>().Sync;
            Assert.That(sync.Type, Is.EqualTo(BagSyncType.Bank));
            Assert.That(sync.Capacity, Is.Null);
            Assert.That(sync.Slots, Is.EqualTo(new[] { new BagSlot(7, null) }));
        }

        [Test]
        public void A_bank_deposit_is_sent_as_a_begin_action_bank_move_from_the_bag_to_the_bank()
        {
            var sent = SendBankMove(new StorageMove(StorageSide.Bag, 4, 40, StorageSide.Storage, 2));

            Assert.That(sent.WorldId, Is.EqualTo(PinnedT1WorldId));
            Assert.That(sent.Move.SourceType, Is.EqualTo(0));
            Assert.That(sent.Move.SourceGridId, Is.EqualTo(4));
            Assert.That(sent.Move.Count, Is.EqualTo(40));
            Assert.That(sent.Move.TargetType, Is.EqualTo(1));
            Assert.That(sent.Move.TargetGridId, Is.EqualTo(2));
        }

        [Test]
        public void A_bank_withdrawal_with_no_chosen_slot_sends_minus_1_as_the_bag_slot()
        {
            var sent = SendBankMove(new StorageMove(StorageSide.Storage, 3, 5, StorageSide.Bag, null));

            Assert.That(sent.Move.SourceType, Is.EqualTo(1));
            Assert.That(sent.Move.TargetType, Is.EqualTo(0));
            Assert.That(sent.Move.TargetGridId, Is.EqualTo(-1));
        }

        [Test]
        public void A_bank_close_is_sent_as_a_begin_action_with_the_action_27_and_no_body()
        {
            _connection.Connect(Host, Port, true);

            _connection.Send(new CloseBankCommand(PinnedT1WorldId));

            var sent = Gate.Sent.Single();
            var packet = new PacketReader(sent.Payload);
            var request = BeginActionRequest.Read(packet);
            Assert.That(sent.Opcode, Is.EqualTo(Opcode.BeginAction));
            Assert.That(request.WorldId, Is.EqualTo(PinnedT1WorldId));
            Assert.That(request.ActionType, Is.EqualTo(27));
            Assert.That(packet.Remaining, Is.Zero);
        }

        [Test]
        public void A_guild_bank_action_of_an_init_reports_the_capacity_and_the_items_of_the_vault()
        {
            Subscribe<VaultChangedEvent>();
            _connection.Connect(Host, Port, true);
            ReceiveGuildBank(new KitbagSync(KitbagInit, 48, new[] { new KitbagSlot(3, BuildSwordGrid()) }));

            _connection.Drain();

            var sync = TakeSingle<VaultChangedEvent>().Sync;
            Assert.That(sync.Type, Is.EqualTo(BagSyncType.Initial));
            Assert.That(sync.Capacity, Is.EqualTo(48));
            Assert.That(sync.Slots.Single().Index, Is.EqualTo(3));
            Assert.That(sync.Slots.Single().Item?.ItemId, Is.EqualTo(Sword));
        }

        [Test]
        public void A_guild_bank_action_after_a_move_reports_the_changed_slots_and_no_capacity()
        {
            Subscribe<VaultChangedEvent>();
            _connection.Connect(Host, Port, true);
            ReceiveGuildBank(new KitbagSync((byte)BagSyncType.Bank, 0, new[] { new KitbagSlot(7, ItemGrid.Empty) }));

            _connection.Drain();

            var sync = TakeSingle<VaultChangedEvent>().Sync;
            Assert.That(sync.Type, Is.EqualTo(BagSyncType.Bank));
            Assert.That(sync.Capacity, Is.Null);
            Assert.That(sync.Slots, Is.EqualTo(new[] { new BagSlot(7, null) }));
        }

        [TestCase(StorageSide.Bag, 4, 40, StorageSide.Storage, 2, "00" + "00" + "0004" + "0028" + "01" + "0002")]
        [TestCase(StorageSide.Storage, 3, 5, StorageSide.Bag, null, "00" + "01" + "0003" + "0005" + "00" + "FFFF")]
        [TestCase(StorageSide.Storage, 3, 0, StorageSide.Storage, 9, "00" + "01" + "0003" + "0000" + "01" + "0009")]
        public void A_vault_move_is_sent_as_the_item_form_of_the_guild_bank_packet(StorageSide source, int sourceSlot,
            int count, StorageSide target, int? targetSlot, string payloadHex)
        {
            _connection.Connect(Host, Port, true);

            _connection.Send(new MoveVaultItemCommand(
                new StorageMove(source, sourceSlot, count, target, targetSlot)));

            var sent = Gate.Sent.Single();
            Assert.That(sent.Opcode, Is.EqualTo(Opcode.GuildBank));
            Assert.That(Convert.ToHexString(sent.Payload), Is.EqualTo(payloadHex));
        }

        [TestCase("0002" + "3000", 0L)]
        [TestCase("000B" + "34323934393637323936" + "00", 4_294_967_296L)]
        public void A_guild_bank_gold_packet_reports_the_gold_of_the_vault(string payloadHex, long gold)
        {
            Subscribe<VaultGoldChangedEvent>();
            _connection.Connect(Host, Port, true);
            Gate.Listener.OnReceived(Opcode.GuildBankGoldNotice, Unhex(payloadHex));

            _connection.Drain();

            Assert.That(TakeSingle<VaultGoldChangedEvent>().Gold, Is.EqualTo(gold));
        }

        [Test]
        public void A_vault_gold_deposit_is_sent_as_the_gold_form_of_the_guild_bank_packet_with_the_action_1()
        {
            AssertVaultGoldPacket(new DepositVaultGoldCommand(1_000), "01" + "01" + "000003E8");
        }

        [Test]
        public void A_vault_gold_withdrawal_is_sent_as_the_gold_form_of_the_guild_bank_packet_with_the_action_0()
        {
            AssertVaultGoldPacket(new WithdrawVaultGoldCommand(2_000_000_000), "01" + "00" + "77359400");
        }

        private void AssertVaultGoldPacket(IServerCommand command, string payloadHex)
        {
            _connection.Connect(Host, Port, true);

            _connection.Send(command);

            var sent = Gate.Sent.Single();
            Assert.That(sent.Opcode, Is.EqualTo(Opcode.GuildBank));
            Assert.That(Convert.ToHexString(sent.Payload), Is.EqualTo(payloadHex));
        }

        [Test]
        public void A_vault_request_is_sent_as_a_begin_action_with_the_action_31_and_no_body()
        {
            _connection.Connect(Host, Port, true);

            _connection.Send(new RequestVaultCommand(PinnedT1WorldId));

            var sent = Gate.Sent.Single();
            var packet = new PacketReader(sent.Payload);
            var request = BeginActionRequest.Read(packet);
            Assert.That(sent.Opcode, Is.EqualTo(Opcode.BeginAction));
            Assert.That(request.WorldId, Is.EqualTo(PinnedT1WorldId));
            Assert.That(request.ActionType, Is.EqualTo(31));
            Assert.That(packet.Remaining, Is.Zero);
        }

        [Test]
        public void A_guild_bank_log_reports_the_number_of_all_entries_and_the_first_page()
        {
            Subscribe<VaultLogReceivedEvent>();
            _connection.Connect(Host, Port, true);
            ReceiveAction(new GuildBankLogNotice(CrabWorldId, 42, 40_000, new GuildBankLogPage(new[]
            {
                new GuildBankLogEntry(0, 1_733_089_008, 2_000_000_000, 0, 22),
                new GuildBankLogEntry(1, 1_733_089_009, 150_000, 0, -31_072),
                new GuildBankLogEntry(2, 1_733_089_010, Sword, 1, 22),
                new GuildBankLogEntry(3, 1_733_089_011, Sword, 40, -1),
            })));

            _connection.Drain();

            var received = TakeSingle<VaultLogReceivedEvent>();
            Assert.That(received.EntryCount, Is.EqualTo(40_000));
            Assert.That(received.Entries, Is.EqualTo(new[]
            {
                new VaultLogEntry(LogTime(8), 22, false, null, 2_000_000_000),
                new VaultLogEntry(LogTime(9), 34_464, true, null, 150_000),
                new VaultLogEntry(LogTime(10), 22, false, Sword, 1),
                new VaultLogEntry(LogTime(11), 65_535, true, Sword, 40),
            }));
        }

        [Test]
        public void A_guild_bank_log_page_reports_its_entries()
        {
            Subscribe<VaultLogPageReceivedEvent>();
            _connection.Connect(Host, Port, true);
            ReceiveAction(new GuildBankLogPageNotice(CrabWorldId, 42,
                new GuildBankLogPage(new[] { new GuildBankLogEntry(1, 1_733_089_009, 5, 0, 22) })));

            _connection.Drain();

            Assert.That(TakeSingle<VaultLogPageReceivedEvent>().Entries,
                Is.EqualTo(new[] { new VaultLogEntry(LogTime(9), 22, true, null, 5) }));
        }

        [Test]
        public void A_vault_log_request_is_sent_as_a_begin_action_with_the_action_33_and_no_body()
        {
            var packet = SendAction(new RequestVaultLogCommand(PinnedT1WorldId));

            var request = BeginActionRequest.Read(packet);
            Assert.That(request.WorldId, Is.EqualTo(PinnedT1WorldId));
            Assert.That(request.ActionType, Is.EqualTo(33));
            Assert.That(packet.Remaining, Is.Zero);
        }

        [Test]
        public void A_vault_log_page_request_is_sent_with_the_action_32_and_the_number_of_entries()
        {
            var packet = SendAction(new RequestVaultLogPageCommand(PinnedT1WorldId, 40_001));

            var request = (GuildBankLogPageRequest)BeginActionRequest.Read(packet);
            Assert.That(request.WorldId, Is.EqualTo(PinnedT1WorldId));
            Assert.That(request.ActionType, Is.EqualTo(32));
            Assert.That(request.EntryCount, Is.EqualTo(40_001));
        }

        private static DateTimeOffset LogTime(int second)
        {
            return new DateTimeOffset(2024, 12, 1, 21, 36, 40, TimeSpan.Zero).AddSeconds(second);
        }

        private void ReceiveAction(ActionNotice notice)
        {
            Gate.Listener.OnReceived(Opcode.NotiAction, Pack(notice.Write));
        }

        private PacketReader SendAction(IServerCommand command)
        {
            _connection.Connect(Host, Port, true);

            _connection.Send(command);

            var sent = Gate.Sent.Single();

            Assert.That(sent.Opcode, Is.EqualTo(Opcode.BeginAction));

            return new PacketReader(sent.Payload);
        }

        private BankMoveRequest SendBankMove(StorageMove move)
        {
            _connection.Connect(Host, Port, true);

            _connection.Send(new MoveBankItemCommand(PinnedT1WorldId, move));

            var sent = Gate.Sent.Single();

            Assert.That(sent.Opcode, Is.EqualTo(Opcode.BeginAction));

            return (BankMoveRequest)BeginActionRequest.Read(new PacketReader(sent.Payload));
        }

        [Test]
        public void An_equip_is_sent_as_a_begin_action_item_use_that_lets_the_server_pick_the_link()
        {
            _connection.Connect(Host, Port, true);

            _connection.Send(new EquipBagItemCommand(PinnedT1WorldId, 2, false));

            var sent = Gate.Sent.Single();
            var request = BeginActionRequest.Read(new PacketReader(sent.Payload));
            Assert.That(sent.Opcode, Is.EqualTo(Opcode.BeginAction));
            Assert.That(request.WorldId, Is.EqualTo(PinnedT1WorldId));
            Assert.That(request.ActionType, Is.EqualTo(ItemUseRequest.Action));
            var use = (ItemUseRequest)request;
            Assert.That((use.GridId, use.TargetGridId), Is.EqualTo(((short)2, ItemUseRequest.FirstFreeLink)));
        }

        [Test]
        public void An_equip_into_the_second_slot_is_sent_with_the_second_link_target()
        {
            _connection.Connect(Host, Port, true);

            _connection.Send(new EquipBagItemCommand(PinnedT1WorldId, 2, true));

            var use = (ItemUseRequest)BeginActionRequest.Read(new PacketReader(Gate.Sent.Single().Payload));
            Assert.That((use.GridId, use.TargetGridId), Is.EqualTo(((short)2, ItemUseRequest.SecondLink)));
        }

        [Test]
        public void A_bag_item_use_is_sent_as_a_begin_action_item_use_with_no_target_item()
        {
            _connection.Connect(Host, Port, true);

            _connection.Send(new UseBagItemCommand(PinnedT1WorldId, 5));

            var sent = Gate.Sent.Single();
            var request = BeginActionRequest.Read(new PacketReader(sent.Payload));
            Assert.That(sent.Opcode, Is.EqualTo(Opcode.BeginAction));
            Assert.That(request.WorldId, Is.EqualTo(PinnedT1WorldId));
            Assert.That(request.ActionType, Is.EqualTo(ItemUseRequest.Action));
            var use = (ItemUseRequest)request;
            Assert.That((use.GridId, use.TargetGridId), Is.EqualTo(((short)5, ItemUseRequest.NoTargetItem)));
        }

        [Test]
        public void An_unequip_is_sent_as_a_begin_action_item_unfix_of_the_link_to_the_bag_slot()
        {
            _connection.Connect(Host, Port, true);

            _connection.Send(new UnequipItemCommand(PinnedT1WorldId, EquipmentSlot.Ring2, 11));

            var sent = Gate.Sent.Single();
            var request = BeginActionRequest.Read(new PacketReader(sent.Payload));
            Assert.That(sent.Opcode, Is.EqualTo(Opcode.BeginAction));
            Assert.That(request.WorldId, Is.EqualTo(PinnedT1WorldId));
            Assert.That(request.ActionType, Is.EqualTo(ItemUnfixRequest.Action));
            var unfix = (ItemUnfixRequest)request;
            Assert.That((unfix.LinkId, unfix.GridId, unfix.DropPosition),
                Is.EqualTo(((byte)8, (short)11, (Point?)null)));
        }

        [Test]
        public void A_bag_item_throw_is_sent_as_a_begin_action_item_throw_at_the_drop_position_in_whole_centimetres()
        {
            _connection.Connect(Host, Port, true);

            _connection.Send(new ThrowBagItemCommand(PinnedT1WorldId, 4, 3, new Vector2(2246.75f, 2826.746f)));

            var sent = Gate.Sent.Single();
            var request = BeginActionRequest.Read(new PacketReader(sent.Payload));
            Assert.That(sent.Opcode, Is.EqualTo(Opcode.BeginAction));
            Assert.That(request.WorldId, Is.EqualTo(PinnedT1WorldId));
            Assert.That(request.ActionType, Is.EqualTo(ItemThrowRequest.Action));
            var throwing = (ItemThrowRequest)request;
            Assert.That((throwing.GridId, throwing.Count, throwing.DropPosition),
                Is.EqualTo(((short)4, (short)3, new Point(224675, 282675))));
        }

        [Test]
        public void A_bag_item_delete_is_sent_as_a_begin_action_item_delete_of_the_bag_slot()
        {
            _connection.Connect(Host, Port, true);

            _connection.Send(new DeleteBagItemCommand(PinnedT1WorldId, 5));

            var sent = Gate.Sent.Single();
            var request = BeginActionRequest.Read(new PacketReader(sent.Payload));
            Assert.That(sent.Opcode, Is.EqualTo(Opcode.BeginAction));
            Assert.That(request.WorldId, Is.EqualTo(PinnedT1WorldId));
            Assert.That(request.ActionType, Is.EqualTo(ItemDeleteRequest.Action));
            Assert.That(((ItemDeleteRequest)request).GridId, Is.EqualTo(5));
        }

        [Test]
        public void Bag_item_actions_count_one_packet_id()
        {
            _connection.Connect(Host, Port, true);

            _connection.Send(new MoveBagItemCommand(PinnedT1WorldId, 0, 1, 6));
            _connection.Send(new EquipBagItemCommand(PinnedT1WorldId, 2, false));
            _connection.Send(new UnequipItemCommand(PinnedT1WorldId, EquipmentSlot.Body, 3));
            _connection.Send(new TakeTemporaryBagItemCommand(PinnedT1WorldId, 0, 1, null));
            _connection.Send(new ThrowBagItemCommand(PinnedT1WorldId, 1, 1, new Vector2(2246.75f, 2826.75f)));
            _connection.Send(new DeleteBagItemCommand(PinnedT1WorldId, 2));
            _connection.Send(new UseBagItemCommand(PinnedT1WorldId, 1));

            Assert.That(Gate.Sent.Select(ReadPacketId), Is.EqualTo(new uint[] { 1, 2, 3, 4, 5, 6, 7 }));
        }

        [Test]
        public void Bag_item_moves_and_character_moves_count_one_packet_id()
        {
            _connection.Connect(Host, Port, true);

            _connection.Send(BuildMoveCommand());
            _connection.Send(new MoveBagItemCommand(PinnedT1WorldId, 0, 1, 6));

            Assert.That(Gate.Sent.Select(ReadPacketId), Is.EqualTo(new uint[] { 1, 2 }));
        }

        [Test]
        public void An_item_failed_action_the_server_sent_for_a_move_in_a_locked_bag_reports_the_bag_locked()
        {
            Subscribe<ItemActionFailedEvent>();
            _connection.Connect(Host, Port, true);
            Gate.Listener.OnReceived(Opcode.NotiAction, Unhex(PinnedObserverMoveInLockedBagHex));

            _connection.Drain();

            Assert.That(TakeSingle<ItemActionFailedEvent>().Failure, Is.EqualTo(ItemActionFailure.BagLocked));
        }

        [Test]
        public void An_item_failed_action_the_server_sent_for_a_throw_out_of_range_reports_too_far()
        {
            Subscribe<ItemActionFailedEvent>();
            _connection.Connect(Host, Port, true);
            Gate.Listener.OnReceived(Opcode.NotiAction, Unhex(PinnedObserverThrowTooFarHex));

            _connection.Drain();

            Assert.That(TakeSingle<ItemActionFailedEvent>().Failure, Is.EqualTo(ItemActionFailure.TooFar));
        }

        [TestCase(1, ItemActionFailure.ItemMissing)]
        [TestCase(2, ItemActionFailure.BagFull)]
        [TestCase(7, ItemActionFailure.BagLocked)]
        [TestCase(17, ItemActionFailure.OutOfBagRange)]
        [TestCase(18, ItemActionFailure.Expired)]
        [TestCase(-4, ItemActionFailure.BagFull, TestName = "The kitbag full code a made item fails with means the bag is full")]
        public void An_item_failed_action_reports_why_the_item_action_failed(short result, ItemActionFailure expected)
        {
            Subscribe<ItemActionFailedEvent>();
            _connection.Connect(Host, Port, true);
            Gate.Listener.OnReceived(Opcode.NotiAction,
                Pack(packet => new ItemFailedNotice(PinnedT1WorldId, 10, result).Write(packet)));

            _connection.Drain();

            Assert.That(TakeSingle<ItemActionFailedEvent>().Failure, Is.EqualTo(expected));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void A_kitbag_lock_state_reports_whether_the_bag_is_locked(bool isLocked)
        {
            Subscribe<BagLockReportedEvent>();
            _connection.Connect(Host, Port, true);
            Gate.Listener.OnReceived(Opcode.KitbagLockState,
                Pack(packet => new KitbagLockStateReply(isLocked).Write(packet)));

            _connection.Drain();

            Assert.That(TakeSingle<BagLockReportedEvent>().IsLocked, Is.EqualTo(isLocked));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void An_enter_map_reply_reports_whether_the_bag_is_locked(bool isLocked)
        {
            Subscribe<MapEnteredEvent>();
            _connection.Connect(Host, Port, true);
            Gate.Listener.OnReceived(Opcode.EnterMap,
                Pack(packet => BuildEnterMapReply(isKitbagLocked: isLocked).Write(packet)));

            _connection.Drain();

            Assert.That(TakeSingle<MapEnteredEvent>().IsBagLocked, Is.EqualTo(isLocked));
        }

        [Test]
        public void An_enter_map_reply_reports_the_bag()
        {
            Subscribe<MapEnteredEvent>();
            _connection.Connect(Host, Port, true);
            Gate.Listener.OnReceived(Opcode.EnterMap, Pack(packet => BuildEnterMapReply(
                kitbag: new[] { new KitbagSlot(0, BuildSwordGrid()), new KitbagSlot(1, ItemGrid.Empty) })
                .Write(packet)));

            _connection.Drain();

            var entered = TakeSingle<MapEnteredEvent>();
            Assert.That(entered.Bag.Capacity, Is.EqualTo(24));
            Assert.That(entered.Bag.Slots.Select(slot => slot.Item?.ItemId), Is.EqualTo(new int?[] { Sword, null }));
        }

        [Test]
        public void An_attribute_sync_reports_the_gold_of_the_character()
        {
            Subscribe<CharacterAttributesChangedEvent>();
            _connection.Connect(Host, Port, true);
            ReceiveAttributeSync(TaskSync, new CharacterAttribute(GoldAttribute, 2_000_000_000));

            _connection.Drain();

            Assert.That(TakeSingle<CharacterAttributesChangedEvent>().Attributes.Gold, Is.EqualTo(2_000_000_000L));
        }

        [Test]
        public void An_enter_map_the_server_refuses_reports_a_failed_begin_play()
        {
            Subscribe<BeginPlayFailedEvent>();
            _connection.Connect(Host, Port, true);
            Gate.Listener.OnReceived(Opcode.EnterMap, Pack(packet => EnterMapReply.Refused(EnterFailed).Write(packet)));

            _connection.Drain();

            Assert.That(TakeSingle<BeginPlayFailedEvent>().Code, Is.EqualTo(ServerErrorCode.EnterFailed));
        }

        [Test]
        public void An_end_play_is_sent_as_the_end_play_packet_with_no_body()
        {
            _connection.Connect(Host, Port, true);

            _connection.Send(new EndPlayCommand());

            var sent = Gate.Sent.Single();
            Assert.That(sent.Opcode, Is.EqualTo(Opcode.EndPlay));
            Assert.That(sent.Payload, Is.Empty);
        }

        [Test]
        public void A_move_is_sent_as_a_begin_action_move_in_whole_centimetres()
        {
            _connection.Connect(Host, Port, true);

            _connection.Send(new MoveCommand(1, [new Vector2(2246.75f, 2826.75f), new Vector2(2244.754f, 2826.746f)]));

            var sent = Gate.Sent.Single();
            var request = BeginActionRequest.Read(new PacketReader(sent.Payload));
            Assert.That(sent.Opcode, Is.EqualTo(Opcode.BeginAction));
            Assert.That(request.WorldId, Is.EqualTo(1));
            Assert.That(request.ActionType, Is.EqualTo(MoveRequest.Action));
            Assert.That(
                ((MoveRequest)request).Path,
                Is.EqualTo(new[] { new Point(224675, 282675), new Point(224475, 282675) }));
        }

        [Test]
        public void A_cast_skill_is_sent_as_a_begin_action_skill_that_walks_then_casts_in_whole_centimetres()
        {
            _connection.Connect(Host, Port, true);

            _connection.Send(new CastSkillCommand(1,
                [new Vector2(2246.75f, 2826.75f), new Vector2(2244.754f, 2826.746f)], 28, CrabWorldId, 67108867));

            var sent = Gate.Sent.Single();
            var request = (SkillRequest)BeginActionRequest.Read(new PacketReader(sent.Payload));
            Assert.That(sent.Opcode, Is.EqualTo(Opcode.BeginAction));
            Assert.That(request.WorldId, Is.EqualTo(1));
            Assert.That(request.PacketId, Is.EqualTo(1));
            Assert.That(request.MoveType, Is.EqualTo(SkillRequest.WalkThenCast));
            Assert.That(request.FightId, Is.Zero);
            Assert.That(request.Path, Is.EqualTo(new[] { new Point(224675, 282675), new Point(224475, 282675) }));
            Assert.That(request.SkillId, Is.EqualTo(28));
            Assert.That(request.TargetId, Is.EqualTo(CrabWorldId));
            Assert.That(request.TargetHandle, Is.EqualTo(67108867));
        }

        [Test]
        public void A_self_cast_is_sent_with_the_caster_ids_and_two_equal_points_at_the_caster()
        {
            _connection.Connect(Host, Port, true);

            _connection.Send(new CastSkillCommand(15,
                [new Vector2(2148.81f, 2649.1f), new Vector2(2148.81f, 2649.1f)], 51, 15, 0x01000007));

            var request = (SkillRequest)BeginActionRequest.Read(new PacketReader(Gate.Sent.Single().Payload));
            Assert.That(request.MoveType, Is.EqualTo(SkillRequest.WalkThenCast));
            Assert.That(request.FightId, Is.Zero);
            Assert.That(request.Path, Is.EqualTo(new[] { new Point(214881, 264910), new Point(214881, 264910) }));
            Assert.That(request.SkillId, Is.EqualTo(51));
            Assert.That(request.TargetId, Is.EqualTo(15));
            Assert.That(request.TargetHandle, Is.EqualTo(0x01000007));
        }

        [Test]
        public void A_ground_cast_is_sent_with_the_ground_point_in_whole_centimetres()
        {
            _connection.Connect(Host, Port, true);

            _connection.Send(new CastSkillOnGroundCommand(15,
                [new Vector2(2148.81f, 2649.1f), new Vector2(2152.004f, 2645.996f)], 35,
                new Vector2(2152.004f, 2645.996f)));

            var sent = Gate.Sent.Single();
            var request = (SkillRequest)BeginActionRequest.Read(new PacketReader(sent.Payload));
            Assert.That(sent.Opcode, Is.EqualTo(Opcode.BeginAction));
            Assert.That(request.WorldId, Is.EqualTo(15));
            Assert.That(request.PacketId, Is.EqualTo(1));
            Assert.That(request.MoveType, Is.EqualTo(SkillRequest.WalkThenCast));
            Assert.That(request.FightId, Is.Zero);
            Assert.That(request.Path, Is.EqualTo(new[] { new Point(214881, 264910), new Point(215200, 264600) }));
            Assert.That(request.SkillId, Is.EqualTo(35));
            Assert.That(request.TargetPoint, Is.EqualTo(new Point(215200, 264600)));
        }

        [Test]
        public void A_range_0_area_cast_is_sent_with_the_caster_position_as_the_ground_point_and_two_equal_points()
        {
            _connection.Connect(Host, Port, true);

            _connection.Send(new CastSkillOnGroundCommand(15,
                [new Vector2(2148.81f, 2649.1f), new Vector2(2148.81f, 2649.1f)], 107,
                new Vector2(2148.81f, 2649.1f)));

            var request = (SkillRequest)BeginActionRequest.Read(new PacketReader(Gate.Sent.Single().Payload));
            Assert.That(request.Path, Is.EqualTo(new[] { new Point(214881, 264910), new Point(214881, 264910) }));
            Assert.That(request.SkillId, Is.EqualTo(107));
            Assert.That(request.TargetPoint, Is.EqualTo(new Point(214881, 264910)));
        }

        [TestCase(1)]
        [TestCase(33)]
        public void A_command_path_needs_2_to_32_points(int pointCount)
        {
            var path = Enumerable.Repeat(new Vector2(2246.75f, 2826.75f), pointCount).ToArray();

            Assert.Throws<ArgumentException>(() => _ = new MoveCommand(1, path));

            Assert.Throws<ArgumentException>(() => _ = new CastSkillCommand(1, path, 28, CrabWorldId, 67108867));
            Assert.Throws<ArgumentException>(() => _ = new CastSkillOnGroundCommand(1, path, 35, path[0]));
        }

        [Test]
        public void Begin_actions_count_their_packet_ids_up_from_one_on_each_connection()
        {
            _connection.Connect(Host, Port, true);
            _connection.Send(BuildMoveCommand());
            _connection.Send(BuildMoveCommand());
            var earlier = Gate;

            _connection.Connect(Host, Port, true);
            _connection.Send(BuildMoveCommand());

            Assert.That(earlier.Sent.Select(ReadPacketId), Is.EqualTo(new uint[] { 1, 2 }));
            Assert.That(Gate.Sent.Select(ReadPacketId), Is.EqualTo(new uint[] { 1 }));
        }

        [Test]
        public void A_stop_move_is_sent_as_the_end_action_packet_with_no_body()
        {
            _connection.Connect(Host, Port, true);

            _connection.Send(new StopMoveCommand());

            var sent = Gate.Sent.Single();
            Assert.That(sent.Opcode, Is.EqualTo(Opcode.EndAction));
            Assert.That(sent.Payload, Is.Empty);
        }

        [Test]
        public void An_end_play_the_server_accepts_reports_the_characters_to_select_from()
        {
            Subscribe<PlayEndedEvent>();
            _connection.Connect(Host, Port, true);
            Gate.Listener.OnReceived(Opcode.EndPlayReply, Pack(packet => EndPlayReply.Accepted(
                4,
                [
                    new CharacterSummary("Blackbeard", "Swordsman", 15, 7, new ushort[CharacterSummary.EquipmentSlots]),
                    new CharacterSummary("Anne", "Explorer", 3, 4, new ushort[CharacterSummary.EquipmentSlots])
                ]).Write(packet)));

            _connection.Drain();

            var ended = TakeSingle<PlayEndedEvent>();
            Assert.That(ended.Characters.Select(character => character.Name), Is.EqualTo(new[] { "Blackbeard", "Anne" }));
            Assert.That(ended.Characters[0].Job, Is.EqualTo("Swordsman"));
            Assert.That(ended.Characters[0].Level, Is.EqualTo(15));
            Assert.That(ended.Characters[0].TypeId, Is.EqualTo(7));
            Assert.That(ended.SlotCap, Is.EqualTo(4));
        }

        [Test]
        public void An_end_play_the_server_accepts_reports_what_each_character_wears()
        {
            Subscribe<PlayEndedEvent>();
            _connection.Connect(Host, Port, true);
            Gate.Listener.OnReceived(Opcode.EndPlayReply, Pack(packet => EndPlayReply.Accepted(
                4,
                [new CharacterSummary("Blackbeard", "Swordsman", 15, 7, BuildEquipmentIds())]).Write(packet)));

            _connection.Drain();

            var look = TakeSingle<PlayEndedEvent>().Characters[0].Look;

            Assert.That(look.HairId, Is.Zero);
            Assert.That(look.EquipmentIds, Is.EqualTo(BuildEquipmentIds().Select(id => (int)id)));
        }

        [Test]
        public void An_end_play_the_server_refuses_reports_its_code()
        {
            Subscribe<EndPlayFailedEvent>();
            _connection.Connect(Host, Port, true);
            Gate.Listener.OnReceived(Opcode.EndPlayReply, Pack(packet => EndPlayReply.Refused(NotPlaying).Write(packet)));

            _connection.Drain();

            Assert.That(TakeSingle<EndPlayFailedEvent>().Code, Is.EqualTo(ServerErrorCode.NotPlaying));
        }

        [Test]
        public void An_appear_packet_reports_the_character_that_came_into_view()
        {
            Subscribe<CharacterAppearedEvent>();
            _connection.Connect(Host, Port, true);
            Gate.Listener.OnReceived(Opcode.CharacterBeginSee, Pack(packet => BuildCrabBeginSee().Write(packet)));

            _connection.Drain();

            var appeared = TakeSingle<CharacterAppearedEvent>();
            Assert.That(appeared.SeeType, Is.EqualTo(SeeType.New));
            Assert.That(appeared.Character.WorldId, Is.EqualTo(CrabWorldId));
            Assert.That(appeared.Character.ControlType, Is.EqualTo(CharacterControlType.Monster));
            Assert.That(appeared.Character.TypeId, Is.EqualTo(107));
            Assert.That(appeared.Character.Name, Is.EqualTo("Crab"));
            Assert.That(appeared.Character.Position, Is.EqualTo(new Vector2(2192.20f, 2767.00f)));
            Assert.That(appeared.Character.Angle, Is.EqualTo(90));
            Assert.That(appeared.Character.Level, Is.EqualTo(3));
            Assert.That(appeared.Character.Hp, Is.EqualTo(40));
            Assert.That(appeared.Character.MaxHp, Is.EqualTo(65));
            Assert.That(appeared.Character.Look!.EquipmentIds, Has.Count.EqualTo(LookInfo.LinkCount).And.All.Zero);
        }

        [Test]
        public void An_appear_packet_reports_the_stall_name_of_the_character()
        {
            Subscribe<CharacterAppearedEvent>();
            _connection.Connect(Host, Port, true);
            Gate.Listener.OnReceived(Opcode.CharacterBeginSee,
                Pack(packet => BuildCrabBeginSee(stallName: "Fresh fruit").Write(packet)));

            _connection.Drain();

            Assert.That(TakeSingle<CharacterAppearedEvent>().Character.StallName, Is.EqualTo("Fresh fruit"));
        }

        [Test]
        public void An_appear_packet_reports_the_npc_type_and_the_side()
        {
            Subscribe<CharacterAppearedEvent>();
            _connection.Connect(Host, Port, true);
            Gate.Listener.OnReceived(Opcode.CharacterBeginSee,
                Pack(packet => BuildCrabBeginSee(npcType: 7, side: 2).Write(packet)));

            _connection.Drain();

            var character = TakeSingle<CharacterAppearedEvent>().Character;
            Assert.That(character.NpcType, Is.EqualTo(7));
            Assert.That(character.Side, Is.EqualTo(2));
        }

        [TestCase((byte)0, NpcQuestMark.None)]
        [TestCase((byte)1, NpcQuestMark.New)]
        [TestCase((byte)2, NpcQuestMark.Ready)]
        [TestCase((byte)4, NpcQuestMark.InProgress)]
        [TestCase((byte)8, NpcQuestMark.None)]
        [TestCase((byte)3, NpcQuestMark.Ready)]
        [TestCase((byte)6, NpcQuestMark.Ready)]
        [TestCase((byte)5, NpcQuestMark.New)]
        [TestCase((byte)12, NpcQuestMark.InProgress)]
        [TestCase((byte)15, NpcQuestMark.Ready)]
        public void An_appear_packet_reports_the_quest_mark_of_the_highest_npc_state_bit(byte npcState,
            NpcQuestMark mark)
        {
            Subscribe<CharacterAppearedEvent>();
            _connection.Connect(Host, Port, true);
            Gate.Listener.OnReceived(Opcode.CharacterBeginSee,
                Pack(packet => BuildCrabBeginSee(npcState: npcState).Write(packet)));

            _connection.Drain();

            Assert.That(TakeSingle<CharacterAppearedEvent>().Character.QuestMark, Is.EqualTo(mark));
        }

        [Test]
        public void An_appear_packet_reports_the_gm_level()
        {
            Subscribe<CharacterAppearedEvent>();
            _connection.Connect(Host, Port, true);
            Gate.Listener.OnReceived(Opcode.CharacterBeginSee,
                Pack(packet => BuildCrabBeginSee(gmLevel: 99).Write(packet)));

            _connection.Drain();

            Assert.That(TakeSingle<CharacterAppearedEvent>().Character.GmLevel, Is.EqualTo(99));
        }

        [TestCase((byte)0x00, PlayerKillingFlags.None)]
        [TestCase((byte)0x01, PlayerKillingFlags.Own)]
        [TestCase((byte)0x02, PlayerKillingFlags.Map)]
        [TestCase((byte)0x04, PlayerKillingFlags.Guild)]
        [TestCase((byte)0xFB, PlayerKillingFlags.Own | PlayerKillingFlags.Map, TestName = "{m}(bits 3-7 not used)")]
        public void An_appear_packet_reports_the_player_killing_flags(byte pkControl, PlayerKillingFlags flags)
        {
            Subscribe<CharacterAppearedEvent>();
            _connection.Connect(Host, Port, true);
            Gate.Listener.OnReceived(Opcode.CharacterBeginSee,
                Pack(packet => BuildCrabBeginSee(pkControl: pkControl).Write(packet)));

            _connection.Drain();

            Assert.That(TakeSingle<CharacterAppearedEvent>().Character.PlayerKilling, Is.EqualTo(flags));
        }

        [Test]
        public void A_pk_control_action_reports_the_new_player_killing_flags_of_the_character()
        {
            Subscribe<PlayerKillingChangedEvent>();
            _connection.Connect(Host, Port, true);
            Gate.Listener.OnReceived(Opcode.NotiAction,
                Pack(packet => new PkControlNotice(PinnedT1WorldId, 42, 0x06).Write(packet)));

            _connection.Drain();

            Assert.That(TakeSingle<PlayerKillingChangedEvent>(),
                Is.EqualTo(new PlayerKillingChangedEvent(PinnedT1WorldId,
                    PlayerKillingFlags.Map | PlayerKillingFlags.Guild)));
        }

        [Test]
        public void A_side_info_reports_the_new_side_of_the_character()
        {
            Subscribe<SideChangedEvent>();
            _connection.Connect(Host, Port, true);
            Gate.Listener.OnReceived(Opcode.SideInfo, Pack(packet => new SideInfo(CrabWorldId, 2).Write(packet)));

            _connection.Drain();

            Assert.That(TakeSingle<SideChangedEvent>(), Is.EqualTo(new SideChangedEvent(CrabWorldId, 2)));
        }

        [Test]
        public void An_item_use_notice_reports_the_item_that_the_character_used()
        {
            Subscribe<ItemUsedEvent>();
            _connection.Connect(Host, Port, true);
            Gate.Listener.OnReceived(Opcode.ItemUseNotice, Pack(packet => new ItemUseNotice(CrabWorldId, 3348).Write(packet)));

            _connection.Drain();

            Assert.That(TakeSingle<ItemUsedEvent>(), Is.EqualTo(new ItemUsedEvent(CrabWorldId, 3348)));
        }

        [Test]
        public void A_character_effect_notice_reports_the_effect_that_starts_on_the_character()
        {
            Subscribe<CharacterEffectStartedEvent>();
            _connection.Connect(Host, Port, true);
            Gate.Listener.OnReceived(Opcode.CharacterEffectNotice, Pack(packet => new CharacterEffectNotice(CrabWorldId, 114).Write(packet)));

            _connection.Drain();

            Assert.That(TakeSingle<CharacterEffectStartedEvent>(), Is.EqualTo(new CharacterEffectStartedEvent(CrabWorldId, 114)));
        }

        [Test]
        public void An_appear_packet_reports_the_move_speed_in_meters_per_second()
        {
            Subscribe<CharacterAppearedEvent>();
            _connection.Connect(Host, Port, true);
            Gate.Listener.OnReceived(Opcode.CharacterBeginSee, Pack(packet => BuildCrabBeginSee().Write(packet)));

            _connection.Drain();

            Assert.That(TakeSingle<CharacterAppearedEvent>().Character.MoveSpeed, Is.EqualTo(3.5f), "350 cm/s in the packet");
        }

        [Test]
        public void An_appear_packet_reports_the_sp_the_job_and_the_experience_of_the_character()
        {
            Subscribe<CharacterAppearedEvent>();
            _connection.Connect(Host, Port, true);
            var attributes = new[]
            {
                new CharacterAttribute(CharacterAttribute.Sp, 30),
                new CharacterAttribute(CharacterAttribute.MaxSp, 45),
                new CharacterAttribute(CharacterAttribute.Job, 2),
                new CharacterAttribute(CharacterAttribute.Experience, 3_000_000_000),
                new CharacterAttribute(CharacterAttribute.LevelThreshold, 2_900_000_000),
                new CharacterAttribute(CharacterAttribute.NextLevelThreshold, 3_100_000_000)
            };
            Gate.Listener.OnReceived(Opcode.CharacterBeginSee,
                Pack(packet => BuildCrabBeginSee(attributes: attributes).Write(packet)));

            _connection.Drain();

            var character = TakeSingle<CharacterAppearedEvent>().Character;
            Assert.That(character.Sp, Is.EqualTo(30));
            Assert.That(character.MaxSp, Is.EqualTo(45));
            Assert.That(character.Job, Is.EqualTo(2));
            Assert.That(character.Experience, Is.EqualTo(3_000_000_000));
            Assert.That(character.LevelThreshold, Is.EqualTo(2_900_000_000));
            Assert.That(character.NextLevelThreshold, Is.EqualTo(3_100_000_000));
        }

        [Test]
        public void A_look_action_reports_the_new_look_of_the_character()
        {
            Subscribe<CharacterLookChangedEvent>();
            _connection.Connect(Host, Port, true);
            var links = Enumerable.Repeat(ItemGrid.Empty, LookInfo.LinkCount).ToArray();
            links[RightHandLink] = new ItemGrid(ShortSword, 0xBEEF, 0, 0, new short[2], new short[2], 0, true, true, 0,
                null, null, null, null);
            var look = LookInfo.OfCharacter(LookInfo.FullSync, 1, ShortHair, links);
            Gate.Listener.OnReceived(Opcode.NotiAction,
                Pack(packet => new LookNotice(CrabWorldId, 42, look).Write(packet)));

            _connection.Drain();

            var changed = TakeSingle<CharacterLookChangedEvent>();
            Assert.That(changed.WorldId, Is.EqualTo(CrabWorldId));
            Assert.That(changed.Look.HairId, Is.EqualTo(ShortHair));
            Assert.That(changed.Look.EquipmentIds[RightHandLink], Is.EqualTo(ShortSword));
            Assert.That(changed.Look.EquipmentIds.Count(id => id != 0), Is.EqualTo(1));
        }

        [Test]
        public void A_look_action_reports_the_durability_and_the_forge_parameter_of_each_link()
        {
            Subscribe<CharacterLookChangedEvent>();
            _connection.Connect(Host, Port, true);
            var links = Enumerable.Repeat(ItemGrid.Empty, LookInfo.LinkCount).ToArray();
            links[RightHandLink] = new ItemGrid(ShortSword, 0xBEEF, 0, 1, new short[] { 1_250, 2_500 }, new short[2], 0,
                true, true, 0, null, 2_001_002, 7, null);
            var look = LookInfo.OfCharacter(LookInfo.FullSync, 1, ShortHair, links);
            Gate.Listener.OnReceived(Opcode.NotiAction,
                Pack(packet => new LookNotice(CrabWorldId, 42, look).Write(packet)));

            _connection.Drain();

            var changed = TakeSingle<CharacterLookChangedEvent>().Look;
            Assert.That(changed.Durabilities![RightHandLink], Is.EqualTo(25), "1250 endure in the packet");
            Assert.That(changed.ForgeParameters![RightHandLink], Is.EqualTo(2_001_002));
            Assert.That(changed.ForgeParameters.Count(forge => forge != 0), Is.EqualTo(1));
        }

        [Test]
        public void A_look_action_reports_the_maximum_energy_of_each_link()
        {
            Subscribe<CharacterLookChangedEvent>();
            _connection.Connect(Host, Port, true);
            var links = Enumerable.Repeat(ItemGrid.Empty, LookInfo.LinkCount).ToArray();
            links[WingsLink] = new ItemGrid(RebirthWings, 0xBEEF, 0, 1, new short[] { 5_000, 5_000 },
                new short[] { 300, 954 }, 0, true, true, 0, null, null, null, null);
            var look = LookInfo.OfCharacter(LookInfo.FullSync, 1, ShortHair, links);
            Gate.Listener.OnReceived(Opcode.NotiAction,
                Pack(packet => new LookNotice(CrabWorldId, 42, look).Write(packet)));

            _connection.Drain();

            var changed = TakeSingle<CharacterLookChangedEvent>().Look;
            Assert.That(changed.Energies![WingsLink], Is.EqualTo(954));
            Assert.That(changed.Energies.Count(energy => energy != 0), Is.EqualTo(1));
        }

        [Test]
        public void A_look_action_reports_the_item_in_each_equipment_slot_of_the_character()
        {
            Subscribe<CharacterLookChangedEvent>();
            _connection.Connect(Host, Port, true);
            var links = Enumerable.Repeat(ItemGrid.Empty, LookInfo.LinkCount).ToArray();
            links[RightHandLink] = BuildSwordGrid();
            ReceiveLook(LookInfo.OfCharacter(LookInfo.FullSync, 1, ShortHair, links));

            _connection.Drain();

            var changed = TakeSingle<CharacterLookChangedEvent>();
            Assert.That(changed.Equipment, Has.Count.EqualTo(34));
            Assert.That(changed.Equipment[(int)EquipmentSlot.RightHand]!.ItemId, Is.EqualTo(Sword));
            Assert.That(changed.Equipment[(int)EquipmentSlot.RightHand]!.ForgeParameter, Is.EqualTo(123_456));
            Assert.That(changed.Equipment.Count(item => item != null), Is.EqualTo(1));
        }

        [Test]
        public void A_look_action_reports_a_totem_marker_as_an_empty_equipment_slot()
        {
            Subscribe<CharacterLookChangedEvent>();
            _connection.Connect(Host, Port, true);
            var links = Enumerable.Repeat(ItemGrid.Empty, LookInfo.LinkCount).ToArray();
            links[(int)EquipmentSlot.Gloves] = new ItemGrid(TotemMarker, 0, 0, 0, new short[2], new short[2],
                0, false, false, 0, null, 0, 0, null);
            ReceiveLook(LookInfo.OfCharacter(LookInfo.FullSync, 1, ShortHair, links));

            _connection.Drain();

            Assert.That(TakeSingle<CharacterLookChangedEvent>().Equipment, Is.All.Null);
        }

        [Test]
        public void An_enter_map_reply_reports_the_fairy_the_character_wears()
        {
            Subscribe<MapEnteredEvent>();
            _connection.Connect(Host, Port, true);
            Gate.Listener.OnReceived(Opcode.EnterMap, Unhex(PinnedFairyEntersHex));

            _connection.Drain();

            Assert.That(TakeSingle<MapEnteredEvent>().Character.Look!.Fairy,
                Is.EqualTo(new Fairy(ItemId: FairyOfLuck, AppearanceItemId: FairyOfLifeApparel, Level: 15, Stamina: 53,
                    MaxStamina: 100, Growth: 150, MaxGrowth: 240)),
                "Fairy of Luck in the Fairy of Life Apparel, endure 2650 / 5000, instance attributes 3, 2, 4, 1 and 5");
        }

        [Test]
        public void The_fairy_stamina_is_the_endure_divided_by_fifty_and_its_level_is_the_sum_of_its_five_stats()
        {
            Subscribe<MapEnteredEvent>();
            _connection.Connect(Host, Port, true);
            var links = BuildLinks();
            links[FairyLink] = BuildFairyGrid(FairyOfLuck, 12_649, 15_000, 1_160, 2_000);
            links[FairyAppearanceLink] = BuildWornGrid(FairyOfLifeApparel);
            Gate.Listener.OnReceived(Opcode.EnterMap, Pack(packet =>
                BuildEnterMapReply(look: LookInfo.OfCharacter(LookInfo.FullSync, 1, ShortHair, links)).Write(packet)));

            _connection.Drain();

            Assert.That(TakeSingle<MapEnteredEvent>().Character.Look!.Fairy,
                Is.EqualTo(new Fairy(ItemId: FairyOfLuck, AppearanceItemId: FairyOfLifeApparel, Level: 13, Stamina: 252,
                    MaxStamina: 300, Growth: 1_160, MaxGrowth: 2_000)),
                "endure 12649 / 15000 in the packet, and the attribute with id 1 is no part of the level");
        }

        [Test]
        public void An_enter_map_reply_of_a_character_with_no_fairy_reports_none()
        {
            Subscribe<MapEnteredEvent>();
            _connection.Connect(Host, Port, true);
            Gate.Listener.OnReceived(Opcode.EnterMap, Unhex(PinnedSwordsmanAtLevelEightyEntersHex));

            _connection.Drain();

            Assert.That(TakeSingle<MapEnteredEvent>().Character.Look!.Fairy, Is.Null);
        }

        [Test]
        public void An_enter_map_reply_of_a_character_whose_fairy_is_not_valid_reports_none()
        {
            Subscribe<MapEnteredEvent>();
            _connection.Connect(Host, Port, true);
            var links = BuildLinks();
            links[FairyLink] = BuildFairyGrid(FairyOfLuck, 12_649, 15_000, 1_160, 2_000, isValid: false);
            Gate.Listener.OnReceived(Opcode.EnterMap, Pack(packet =>
                BuildEnterMapReply(look: LookInfo.OfCharacter(LookInfo.FullSync, 1, ShortHair, links)).Write(packet)));

            _connection.Drain();

            Assert.That(TakeSingle<MapEnteredEvent>().Character.Look!.Fairy, Is.Null);
        }

        [Test]
        public void An_appear_packet_reports_the_fairy_of_the_character_that_came_into_view()
        {
            Subscribe<CharacterAppearedEvent>();
            _connection.Connect(Host, Port, true);
            var links = BuildLinks();
            links[FairyLink] = BuildFairyGrid(FairyOfEvil, 5_000, 15_000, 0, 1_500);
            var beginSee = BuildCrabBeginSee(LookInfo.OfCharacter(LookInfo.FullSync, 1, ShortHair, links));
            Gate.Listener.OnReceived(Opcode.CharacterBeginSee, Pack(packet => beginSee.Write(packet)));

            _connection.Drain();

            Assert.That(TakeSingle<CharacterAppearedEvent>().Character.Look!.Fairy,
                Is.EqualTo(new Fairy(ItemId: FairyOfEvil, AppearanceItemId: null, Level: 13, Stamina: 100,
                    MaxStamina: 300, Growth: 0, MaxGrowth: 1_500)),
                "no appearance item worn");
        }

        [Test]
        public void An_item_data_sync_reports_the_fairy_condition_and_no_look_change()
        {
            Subscribe<CharacterLookChangedEvent>();
            Subscribe<FairyConditionChangedEvent>();
            _connection.Connect(Host, Port, true);
            var links = BuildLinks();
            links[FairyLink] = BuildFairyGrid(FairyOfLuck, 12_599, 0, 1_200, 0);
            links[FairyAppearanceLink] = BuildWornGrid(FairyOfLifeApparel);
            ReceiveLook(LookInfo.OfCharacter(LookInfo.ItemDataSync, 1, ShortHair, links));

            _connection.Drain();

            var changed = TakeSingle<FairyConditionChangedEvent>();
            Assert.That(changed.WorldId, Is.EqualTo(CrabWorldId));
            Assert.That(changed.ItemId, Is.EqualTo(FairyOfLuck));
            Assert.That(changed.Stamina, Is.EqualTo(251), "the current endure 12599, divided by 50");
            Assert.That(changed.Growth, Is.EqualTo(1_200));
        }

        [Test]
        public void An_item_data_sync_of_a_character_with_no_fairy_reports_nothing()
        {
            Subscribe<CharacterLookChangedEvent>();
            Subscribe<FairyConditionChangedEvent>();
            _connection.Connect(Host, Port, true);
            var links = BuildLinks();
            links[RightHandLink] = BuildWornGrid(ShortSword);
            ReceiveLook(LookInfo.OfCharacter(LookInfo.ItemDataSync, 1, ShortHair, links));

            _connection.Drain();

            Assert.That(_delivered, Is.Empty);
        }

        [Test]
        public void A_look_switch_to_another_fairy_reports_the_new_fairy_in_full()
        {
            Subscribe<CharacterLookChangedEvent>();
            _connection.Connect(Host, Port, true);
            Gate.Listener.OnReceived(Opcode.NotiAction, Unhex(PinnedFairySwapHex));

            _connection.Drain();

            var changed = TakeSingle<CharacterLookChangedEvent>();
            Assert.That(changed.WorldId, Is.EqualTo(PinnedFairyWorldId));
            Assert.That(changed.Look.Fairy,
                Is.EqualTo(new Fairy(ItemId: FairyOfEvil, AppearanceItemId: FairyOfLifeApparel, Level: 0, Stamina: 99,
                    MaxStamina: 100, Growth: 240, MaxGrowth: 240)),
                "Fairy of Evil, swapped in for the Fairy of Luck");
        }

        [Test]
        public void A_look_switch_after_the_fairy_was_taken_off_reports_none()
        {
            Subscribe<CharacterLookChangedEvent>();
            _connection.Connect(Host, Port, true);
            Gate.Listener.OnReceived(Opcode.NotiAction, Unhex(PinnedFairyRemovedHex));

            _connection.Drain();

            Assert.That(TakeSingle<CharacterLookChangedEvent>().Look.Fairy, Is.Null);
        }

        [Test]
        public void A_look_action_on_a_ship_reports_the_ship_bow_and_engine_it_shows()
        {
            Subscribe<ShipLookChangedEvent>();
            _connection.Connect(Host, Port, true);
            var look = LookInfo.OfBoat(LookInfo.ItemDataSync, 301, new BoatLook(401, 11, 115, 1, 21, 62, 73));
            Gate.Listener.OnReceived(Opcode.NotiAction,
                Pack(packet => new LookNotice(CrabWorldId, 42, look).Write(packet)));

            _connection.Drain();

            var changed = TakeSingle<ShipLookChangedEvent>();
            Assert.That(changed.WorldId, Is.EqualTo(CrabWorldId));
            Assert.That((changed.Look.ShipId, changed.Look.BowId, changed.Look.EngineId), Is.EqualTo((11, 115, 21)));
        }

        [Test]
        public void An_appear_packet_of_a_ship_reports_the_ship_it_shows_and_no_character_look()
        {
            Subscribe<CharacterAppearedEvent>();
            _connection.Connect(Host, Port, true);
            var ship = BuildCrabBeginSee(LookInfo.OfBoat(0, 301, new BoatLook(401, 11, 115, 1, 21, 62, 73)));
            Gate.Listener.OnReceived(Opcode.CharacterBeginSee, Pack(packet => ship.Write(packet)));

            _connection.Drain();

            var appeared = TakeSingle<CharacterAppearedEvent>().Character;
            Assert.That(appeared.Look, Is.Null);
            Assert.That((appeared.ShipLook!.ShipId, appeared.ShipLook.BowId, appeared.ShipLook.EngineId),
                Is.EqualTo((11, 115, 21)));
        }

        [Test]
        public void A_move_action_reports_the_points_the_character_travelled_in_meters()
        {
            Subscribe<CharacterMovedEvent>();
            _connection.Connect(Host, Port, true);
            ReceiveMove(new MoveInfo(0, null, [new Point(220349, 277825), new Point(219965, 277825)]));

            _connection.Drain();

            var moved = TakeSingle<CharacterMovedEvent>();
            Assert.That(moved.WorldId, Is.EqualTo(CrabWorldId));
            Assert.That(moved.Points, Is.EqualTo(new[] { new Vector2(2203.49f, 2778.25f), new Vector2(2199.65f, 2778.25f) }));
            Assert.That(moved.MoveState, Is.EqualTo(MoveStates.None));
            Assert.That(moved.StopState, Is.Null);
        }

        [Test]
        public void A_move_action_that_ends_reports_why_and_the_state_the_character_stops_in()
        {
            Subscribe<CharacterMovedEvent>();
            _connection.Connect(Host, Port, true);
            ReceiveMove(new MoveInfo(2, 1, [new Point(220349, 277825), new Point(220349, 277825)]));

            _connection.Drain();

            var moved = TakeSingle<CharacterMovedEvent>();
            Assert.That(moved.MoveState, Is.EqualTo(MoveStates.Block));
            Assert.That(moved.StopState, Is.EqualTo(1));
        }

        [TestCase(0x01, MoveStates.Arrive)]
        [TestCase(0x02, MoveStates.Block)]
        [TestCase(0x04, MoveStates.Cancel)]
        [TestCase(0x08, MoveStates.InRange)]
        [TestCase(0x10, MoveStates.NoTarget)]
        [TestCase(0x20, MoveStates.CannotMove)]
        [TestCase(0x06, MoveStates.Block | MoveStates.Cancel)]
        public void A_move_action_reports_each_way_a_move_ends(short packetState, MoveStates expected)
        {
            Subscribe<CharacterMovedEvent>();
            _connection.Connect(Host, Port, true);
            ReceiveMove(new MoveInfo(packetState, 1, [new Point(219965, 277825), new Point(219849, 277825)]));

            _connection.Drain();

            Assert.That(TakeSingle<CharacterMovedEvent>().MoveState, Is.EqualTo(expected));
        }

        [Test]
        public void A_move_action_with_no_points_reports_nothing_and_is_logged()
        {
            Subscribe<CharacterMovedEvent>();
            _connection.Connect(Host, Port, true);
            ReceiveMove(new MoveInfo(0, null, []));

            _connection.Drain();

            Assert.That(_delivered, Is.Empty);
            Assert.That(_log.Entries.Single().Level, Is.EqualTo(LogLevel.Info));
        }

        [Test]
        public void An_action_that_is_neither_a_look_nor_a_move_reports_nothing_and_is_logged()
        {
            Subscribe<CharacterLookChangedEvent>();
            _connection.Connect(Host, Port, true);
            Gate.Listener.OnReceived(Opcode.NotiAction,
                Pack(packet => new UnreadActionNotice(CrabWorldId, 42, SkillAction).Write(packet)));

            _connection.Drain();

            Assert.That(_delivered, Is.Empty);
            Assert.That(_log.Entries.Single().Level, Is.EqualTo(LogLevel.Info));
            Assert.That(_log.Entries.Single().Message, Does.Contain(Opcode.NotiAction.ToString()));
        }

        [Test]
        public void A_skill_target_action_reports_the_hit_and_the_new_hp_of_the_target()
        {
            Subscribe<CharacterHitEvent>();
            _connection.Connect(Host, Port, true);
            ReceiveSkillTarget(0, new Point(220416, 278016));

            _connection.Drain();

            var hit = TakeSingle<CharacterHitEvent>();
            Assert.That(hit.WorldId, Is.EqualTo(CrabWorldId));
            Assert.That(hit.SourceId, Is.EqualTo(PinnedWorldId));
            Assert.That(hit.SkillId, Is.EqualTo(25));
            Assert.That(hit.Target, Is.EqualTo(new HitResult(false, new ChangedAttributes { Hp = 32 })));
            Assert.That(hit.Source, Is.Null);
            Assert.That(hit.IsCritical, Is.True);
            Assert.That(hit.IsMissed, Is.False);
            Assert.That(hit.KnockBackPosition, Is.EqualTo(new Vector2(2204.16f, 2780.16f)));
            Assert.That(hit.FightId, Is.EqualTo(1));
            Assert.That(hit.SourcePosition, Is.EqualTo(new Vector2(2203.49f, 2778.25f)));
        }

        [Test]
        public void A_skill_source_action_reports_the_cast_its_target_and_the_attacker_blocks()
        {
            Subscribe<CharacterCastEvent>();
            _connection.Connect(Host, Port, true);
            ReceiveSkillSource(0, SkillSourceNotice.EntityTarget);

            _connection.Drain();

            var cast = TakeSingle<CharacterCastEvent>();
            Assert.That(cast.WorldId, Is.EqualTo(PinnedWorldId));
            Assert.That(cast.FightId, Is.EqualTo(7));
            Assert.That(cast.SkillId, Is.EqualTo(28));
            Assert.That(cast.SkillTime, Is.EqualTo(TimeSpan.FromSeconds(1.2)));
            Assert.That(cast.TargetId, Is.EqualTo(CrabWorldId));
            Assert.That(cast.TargetPosition, Is.EqualTo(new Vector2(2192.2f, 2767f)));
            Assert.That(cast.FightState, Is.EqualTo(FightStates.None));
            Assert.That(cast.Attributes, Is.EqualTo(new ChangedAttributes { Sp = 80 }));
            Assert.That(cast.SkillStates, Is.EqualTo(new[] { new CharacterSkillState(10, 2) }));
        }

        [Test]
        public void A_skill_source_action_on_a_point_has_a_target_position_and_no_target_id()
        {
            Subscribe<CharacterCastEvent>();
            _connection.Connect(Host, Port, true);
            ReceiveSkillSource(0, SkillSourceNotice.PointTarget);

            _connection.Drain();

            var cast = TakeSingle<CharacterCastEvent>();
            Assert.That(cast.TargetId, Is.Null);
            Assert.That(cast.TargetPosition, Is.EqualTo(new Vector2(2192.2f, 2767f)));
        }

        [Test]
        public void A_skill_source_action_with_no_target_has_no_target_id_and_no_target_position()
        {
            Subscribe<CharacterCastEvent>();
            _connection.Connect(Host, Port, true);
            ReceiveSkillSource(0x0010, 0);

            _connection.Drain();

            var cast = TakeSingle<CharacterCastEvent>();
            Assert.That(cast.TargetId, Is.Null);
            Assert.That(cast.TargetPosition, Is.Null);
            Assert.That(cast.FightState, Is.EqualTo(FightStates.NoTarget));
        }

        [Test]
        public void A_skill_source_action_reports_each_bit_of_the_fight_state()
        {
            Subscribe<CharacterCastEvent>();
            _connection.Connect(Host, Port, true);
            ReceiveSkillSource(0x0280, SkillSourceNotice.EntityTarget);

            _connection.Drain();

            var fightState = TakeSingle<CharacterCastEvent>().FightState;
            Assert.That(fightState, Is.EqualTo(FightStates.Cancel | FightStates.TargetDead));
            Assert.That(fightState.HasFlag(FightStates.TargetDead), Is.True);
        }

        [Test]
        public void A_scorpion_kill_the_server_sent_reports_a_dead_target_with_hp_below_zero()
        {
            Subscribe<CharacterHitEvent>();
            _connection.Connect(Host, Port, true);
            Gate.Listener.OnReceived(Opcode.NotiAction,
                new PacketReader(Fixtures.ReadPacket("skill-target-scorpion-kill")));

            _connection.Drain();

            var hit = TakeSingle<CharacterHitEvent>();
            Assert.That(hit.WorldId, Is.EqualTo(20));
            Assert.That(hit.SourceId, Is.EqualTo(0xB0003297));
            Assert.That(hit.Target, Is.EqualTo(new HitResult(true, new ChangedAttributes { Hp = -11 })));
            Assert.That(hit.Source, Is.EqualTo(new HitResult(false, new ChangedAttributes())));
        }

        [Test]
        public void A_skill_target_action_with_the_dead_fight_state_reports_a_dead_target()
        {
            Subscribe<CharacterHitEvent>();
            _connection.Connect(Host, Port, true);
            ReceiveSkillTarget(FightResult.DeadState | 0x0001, null);

            _connection.Drain();

            var hit = TakeSingle<CharacterHitEvent>();
            Assert.That(hit.Target.IsDead, Is.True);
            Assert.That(hit.KnockBackPosition, Is.Null);
        }

        [Test]
        public void A_skill_target_action_with_the_dead_fight_state_in_the_source_block_reports_a_dead_source()
        {
            Subscribe<CharacterHitEvent>();
            _connection.Connect(Host, Port, true);
            var source = new FightResult(FightResult.DeadState, 3,
                [new CharacterAttribute(CharacterAttribute.Hp, -4)], null);
            ReceiveSkillTarget(0, null, source);

            _connection.Drain();

            var hit = TakeSingle<CharacterHitEvent>();
            Assert.That(hit.Target.IsDead, Is.False);
            Assert.That(hit.Source, Is.EqualTo(new HitResult(true, new ChangedAttributes { Hp = -4 })));
        }

        [Test]
        public void A_skill_target_action_passes_on_the_target_states_with_no_time_and_drops_the_source_states()
        {
            Subscribe<CharacterHitEvent>();
            _connection.Connect(Host, Port, true);
            var states = new SkillStateSync(500_000, [new SkillState(10, 2, 30, 499_000), new SkillState(11, 1, 0, 0)]);
            var source = new FightResult(0, 3, [], states);
            ReceiveSkillTarget(0, null, source, targetStates: states);

            _connection.Drain();

            var hit = TakeSingle<CharacterHitEvent>();
            Assert.That(hit.Target.SkillStates,
                Is.EqualTo(new[] { new CharacterSkillState(10, 2), new CharacterSkillState(11, 1) }));
            Assert.That(hit.Source!.SkillStates, Is.Null);
        }

        [Test]
        public void A_skill_target_action_with_no_target_state_block_has_no_target_states()
        {
            Subscribe<CharacterHitEvent>();
            _connection.Connect(Host, Port, true);
            ReceiveSkillTarget(0, null);

            _connection.Drain();

            Assert.That(TakeSingle<CharacterHitEvent>().Target.SkillStates, Is.Null);
        }

        [Test]
        public void A_skill_source_action_with_more_states_than_bytes_passes_on_the_pairs_it_has()
        {
            Subscribe<CharacterCastEvent>();
            _connection.Connect(Host, Port, true);
            var body = Pack(packet => new SkillSourceNotice(PinnedWorldId, 42, 7, 90, 0, 1, 28, 1200, 0, 0, default, 0,
                [], []).Write(packet)).Bytes.ToArray();
            body[^1] = 3;

            Gate.Listener.OnReceived(Opcode.NotiAction, new PacketReader([.. body, 0x0A, 0x02, 0x0B, 0x01]));

            _connection.Drain();

            Assert.That(TakeSingle<CharacterCastEvent>().SkillStates,
                Is.EqualTo(new[] { new CharacterSkillState(10, 2), new CharacterSkillState(11, 1) }));
        }

        [Test]
        public void A_skill_source_action_with_fewer_states_than_bytes_passes_on_the_counted_pairs()
        {
            Subscribe<CharacterCastEvent>();
            _connection.Connect(Host, Port, true);
            var body = Pack(packet => new SkillSourceNotice(PinnedWorldId, 42, 7, 90, 0, 1, 28, 1200, 0, 0, default, 0,
                [], [new SkillStateLevel(10, 2)]).Write(packet)).Bytes.ToArray();

            Gate.Listener.OnReceived(Opcode.NotiAction, new PacketReader([.. body, 0x0B, 0x01]));

            _connection.Drain();

            Assert.That(TakeSingle<CharacterCastEvent>().SkillStates,
                Is.EqualTo(new[] { new CharacterSkillState(10, 2) }));
        }

        [Test]
        public void A_state_sync_with_no_states_reports_an_empty_state_list_of_the_character()
        {
            Subscribe<SkillStatesChangedEvent>();
            _connection.Connect(Host, Port, true);
            ReceiveStateSync(500_000);

            _connection.Drain();

            var changed = TakeSingle<SkillStatesChangedEvent>();
            Assert.That(changed.WorldId, Is.EqualTo(CrabWorldId));
            Assert.That(changed.States, Is.Empty);
        }

        [Test]
        public void A_state_sync_reports_each_state_with_its_level_its_time_left_in_whole_seconds_and_its_duration()
        {
            Subscribe<SkillStatesChangedEvent>();
            _connection.Connect(Host, Port, true);
            ReceiveStateSync(500_999, new SkillState(43, 1, 30, 490_500), new SkillState(83, 3, 0, 0),
                new SkillState(45, 2, 5, 400_000));

            _connection.Drain();

            Assert.That(TakeSingle<SkillStatesChangedEvent>().States, Is.EqualTo(new[]
            {
                new CharacterSkillState(43, 1, TimeSpan.FromSeconds(20), TimeSpan.FromSeconds(30)),
                new CharacterSkillState(83, 3), new CharacterSkillState(45, 2, TimeSpan.Zero, TimeSpan.FromSeconds(5)),
            }));
        }

        [Test]
        public void A_pinned_stealth_sync_reports_the_seconds_left_of_its_21_seconds()
        {
            Subscribe<SkillStatesChangedEvent>();
            _connection.Connect(Host, Port, true);
            Gate.Listener.OnReceived(Opcode.SkillStateSync, Unhex(PinnedStealthSyncHex));

            _connection.Drain();

            var changed = TakeSingle<SkillStatesChangedEvent>();
            Assert.That(changed.WorldId, Is.EqualTo(15));
            Assert.That(changed.States,
                Is.EqualTo(new[]
                {
                    new CharacterSkillState(43, 1, TimeSpan.FromSeconds(20), TimeSpan.FromSeconds(21)),
                }));
        }

        [Test]
        public void A_pinned_stealth_cast_hit_on_the_caster_passes_on_the_state_with_no_time()
        {
            Subscribe<CharacterHitEvent>();
            _connection.Connect(Host, Port, true);
            Gate.Listener.OnReceived(Opcode.NotiAction, Unhex(PinnedStealthHitHex));

            _connection.Drain();

            var hit = TakeSingle<CharacterHitEvent>();
            Assert.That(hit.WorldId, Is.EqualTo(15));
            Assert.That(hit.SkillId, Is.EqualTo(123));
            Assert.That(hit.Target.SkillStates, Is.EqualTo(new[] { new CharacterSkillState(43, 1) }));
            Assert.That(hit.Source, Is.Null);
        }

        [Test]
        public void A_state_sync_with_one_state_reports_that_state()
        {
            Subscribe<SkillStatesChangedEvent>();
            _connection.Connect(Host, Port, true);
            ReceiveStateSync(0xF0000000, new SkillState(43, 1, 30, 0xEFFFFC18));

            _connection.Drain();

            Assert.That(TakeSingle<SkillStatesChangedEvent>().States,
                Is.EqualTo(new[]
                {
                    new CharacterSkillState(43, 1, TimeSpan.FromSeconds(29), TimeSpan.FromSeconds(30)),
                }));
        }

        [Test]
        public void An_enter_map_reply_reports_the_states_of_the_character()
        {
            Subscribe<MapEnteredEvent>();
            _connection.Connect(Host, Port, true);
            var ship = BuildShip(skillStates: [new SkillState(12, 1, 0, 0)]);
            Gate.Listener.OnReceived(Opcode.EnterMap, Pack(packet => BuildEnterMapReply(ships: [ship],
                serverTime: 10_000, skillStates: [new SkillState(43, 1, 60, 9_000)]).Write(packet)));

            _connection.Drain();

            Assert.That(TakeSingle<MapEnteredEvent>().SkillStates,
                Is.EqualTo(new[]
                {
                    new CharacterSkillState(43, 1, TimeSpan.FromSeconds(59), TimeSpan.FromSeconds(60)),
                }));
        }

        [Test]
        public void An_enter_map_reply_reports_the_states_of_each_own_ship_by_ship_world_id()
        {
            Subscribe<MapEnteredEvent>();
            _connection.Connect(Host, Port, true);
            var first = BuildShip(serverTime: 10_000, skillStates: [new SkillState(12, 1, 20, 10_000)]);
            var second = BuildShip(ShipWorldId + 1, 5_000, [new SkillState(45, 2, 0, 0), new SkillState(83, 3, 9, 2_000)]);
            Gate.Listener.OnReceived(Opcode.EnterMap, Pack(packet => BuildEnterMapReply(ships: [first, second],
                serverTime: 10_000, skillStates: [new SkillState(43, 1, 60, 9_000)]).Write(packet)));

            _connection.Drain();

            var states = TakeSingle<MapEnteredEvent>().ShipSkillStates;
            Assert.That(states.Keys, Is.EquivalentTo(new[] { ShipWorldId, ShipWorldId + 1 }));
            Assert.That(states[ShipWorldId],
                Is.EqualTo(new[] { new CharacterSkillState(12, 1, TimeSpan.FromSeconds(20), TimeSpan.FromSeconds(20)) }));
            Assert.That(states[ShipWorldId + 1],
                Is.EqualTo(new[]
                {
                    new CharacterSkillState(45, 2),
                    new CharacterSkillState(83, 3, TimeSpan.FromSeconds(6), TimeSpan.FromSeconds(9)),
                }));
        }

        [Test]
        public void An_appear_packet_reports_the_states_of_the_character()
        {
            Subscribe<CharacterAppearedEvent>();
            _connection.Connect(Host, Port, true);
            Gate.Listener.OnReceived(Opcode.CharacterBeginSee, Pack(packet => BuildCrabBeginSee(serverTime: 10_000,
                skillStates: [new SkillState(45, 2, 5, 8_000), new SkillState(83, 3, 0, 0)]).Write(packet)));

            _connection.Drain();

            Assert.That(TakeSingle<CharacterAppearedEvent>().SkillStates, Is.EqualTo(new[]
            {
                new CharacterSkillState(45, 2, TimeSpan.FromSeconds(3), TimeSpan.FromSeconds(5)),
                new CharacterSkillState(83, 3),
            }));
        }

        [Test]
        public void An_own_ship_add_reports_the_state_list_of_the_ship()
        {
            Subscribe<SkillStatesChangedEvent>();
            _connection.Connect(Host, Port, true);
            var ship = BuildShip(serverTime: 10_000, skillStates: [new SkillState(12, 1, 20, 10_000)]);
            Gate.Listener.OnReceived(Opcode.AddItemCharacter,
                Pack(packet => new AddItemCharacterNotice(1, ship).Write(packet)));

            _connection.Drain();

            var changed = TakeSingle<SkillStatesChangedEvent>();
            Assert.That(changed.WorldId, Is.EqualTo(ShipWorldId));
            Assert.That(changed.States,
                Is.EqualTo(new[]
                {
                    new CharacterSkillState(12, 1, TimeSpan.FromSeconds(20), TimeSpan.FromSeconds(20)),
                }));
        }

        [Test]
        public void A_failed_action_reports_the_character_the_action_and_the_reason()
        {
            Subscribe<ActionFailedEvent>();
            _connection.Connect(Host, Port, true);
            ReceiveFailedAction(AlreadyActing);

            _connection.Drain();

            var failed = TakeSingle<ActionFailedEvent>();
            Assert.That(failed.WorldId, Is.EqualTo(1));
            Assert.That(failed.ActionType, Is.EqualTo(MoveRequest.Action));
            Assert.That(failed.Reason, Is.EqualTo(ActionFailureReason.AlreadyActing));
        }

        [TestCase(0, ActionFailureReason.Forbidden)]
        [TestCase(1, ActionFailureReason.AlreadyActing)]
        [TestCase(2, ActionFailureReason.BadPath)]
        [TestCase(3, ActionFailureReason.CannotMove)]
        [TestCase(4, ActionFailureReason.NoSkill)]
        [TestCase(5, ActionFailureReason.NoTarget)]
        [TestCase(7, ActionFailureReason.SkillMismatch)]
        public void A_failed_action_reports_each_reason_an_action_is_refused(byte packetReason,
            ActionFailureReason expected)
        {
            Subscribe<ActionFailedEvent>();
            _connection.Connect(Host, Port, true);
            ReceiveFailedAction(packetReason);

            _connection.Drain();

            Assert.That(TakeSingle<ActionFailedEvent>().Reason, Is.EqualTo(expected));
        }

        [Test]
        public void A_pre_move_time_reports_its_milliseconds()
        {
            Subscribe<PreMoveTimeChangedEvent>();
            _connection.Connect(Host, Port, true);
            Gate.Listener.OnReceived(Opcode.PreMoveTime, Pack(packet => new PreMoveTime(500).Write(packet)));

            _connection.Drain();

            Assert.That(TakeSingle<PreMoveTimeChangedEvent>().Milliseconds, Is.EqualTo(500));
        }

        [Test]
        public void A_drop_rate_request_is_sent_with_no_payload()
        {
            _connection.Connect(Host, Port, true);

            _connection.Send(new RequestDropRateCommand());

            var sent = Gate.Sent.Single();
            Assert.That(sent.Opcode, Is.EqualTo(Opcode.RequestDropRate));
            Assert.That(sent.Payload, Is.Empty);
        }

        [Test]
        public void An_experience_rate_request_is_sent_with_no_payload()
        {
            _connection.Connect(Host, Port, true);

            _connection.Send(new RequestExperienceRateCommand());

            var sent = Gate.Sent.Single();
            Assert.That(sent.Opcode, Is.EqualTo(Opcode.RequestExperienceRate));
            Assert.That(sent.Payload, Is.Empty);
        }

        [Test]
        public void A_drop_rate_reply_reports_the_rate()
        {
            Subscribe<DropRateReportedEvent>();
            _connection.Connect(Host, Port, true);
            Gate.Listener.OnReceived(Opcode.RequestDropRateReply, Pack(packet => new RateReply(2.05f).Write(packet)));

            _connection.Drain();

            Assert.That(TakeSingle<DropRateReportedEvent>().Rate, Is.EqualTo(2.05f));
        }

        [Test]
        public void An_experience_rate_reply_reports_the_rate()
        {
            Subscribe<ExperienceRateReportedEvent>();
            _connection.Connect(Host, Port, true);
            Gate.Listener.OnReceived(Opcode.RequestExperienceRateReply,
                Pack(packet => new RateReply(1.5f).Write(packet)));

            _connection.Drain();

            Assert.That(TakeSingle<ExperienceRateReportedEvent>().Rate, Is.EqualTo(1.5f));
        }

        [Test]
        public void An_enter_map_reply_reports_the_own_ships_and_the_main_character()
        {
            Subscribe<MapEnteredEvent>();
            _connection.Connect(Host, Port, true);
            Gate.Listener.OnReceived(Opcode.EnterMap, Pack(packet =>
                BuildEnterMapReply(ships: new[] { BuildShip() }, mainCharacterId: ShipWorldId).Write(packet)));

            _connection.Drain();

            var entered = TakeSingle<MapEnteredEvent>();
            Assert.That(entered.MainCharacterId, Is.EqualTo(ShipWorldId));
            var ship = entered.Ships.Single();
            Assert.That(ship.WorldId, Is.EqualTo(ShipWorldId));
            Assert.That(ship.TypeId, Is.EqualTo(302));
            Assert.That(ship.Name, Is.EqualTo("Swordfish"));
            Assert.That(ship.Position, Is.EqualTo(new Vector2(2260f, 2829f)));
            Assert.That(ship.Hp, Is.EqualTo(900));
            Assert.That(ship.ShipLook!.ShipId, Is.EqualTo(1));
            Assert.That(ship.ShipLook.EngineId, Is.EqualTo(3));
        }

        [Test]
        public void An_enter_map_reply_reports_the_default_skill_and_the_handle_of_the_character()
        {
            Subscribe<MapEnteredEvent>();
            _connection.Connect(Host, Port, true);
            Gate.Listener.OnReceived(Opcode.EnterMap, Pack(packet => BuildEnterMapReply().Write(packet)));

            _connection.Drain();

            var entered = TakeSingle<MapEnteredEvent>();
            Assert.That(entered.SkillBag.DefaultSkillId, Is.EqualTo(28));
            Assert.That(entered.Character.Handle, Is.EqualTo(33566253));
        }

        [Test]
        public void An_enter_map_reply_reports_the_skill_bag_of_the_character_as_a_full_sync()
        {
            Subscribe<MapEnteredEvent>();
            _connection.Connect(Host, Port, true);
            var skills = new[]
            {
                new SkillSlot(28, 1, 1, 0, 0, 0, 0, new short[] { 0 }),
                new SkillSlot(65, 1, 4, 22, 0, 0, 9000, new short[] { 4, 300, 0, 0 })
            };
            Gate.Listener.OnReceived(Opcode.EnterMap,
                Pack(packet => BuildEnterMapReply(skillBag: skills).Write(packet)));

            _connection.Drain();

            var skillBag = TakeSingle<MapEnteredEvent>().SkillBag;
            Assert.That(skillBag.WorldId, Is.EqualTo(1));
            Assert.That(skillBag.SyncType, Is.EqualTo(SkillBagSyncType.Initial));
            Assert.That(skillBag.DefaultSkillId, Is.EqualTo(28));
            Assert.That(skillBag.Skills, Is.EqualTo(new[]
            {
                new BagSkill(28, true, 1, 0, 0, 0, 0f, CastArea.None),
                new BagSkill(65, true, 4, 22, 0, 0, 9f, new CastArea(AreaShape.Circle) { Radius = 3f })
            }));
        }

        [Test]
        public void A_skill_bag_sync_reports_the_world_the_sync_type_the_default_skill_and_the_skills()
        {
            Subscribe<SkillBagChangedEvent>();
            _connection.Connect(Host, Port, true);
            var skill = new SkillSlot(87, 0, 3, 35, 2, 15, 1500, new short[] { 0 });
            Gate.Listener.OnReceived(Opcode.SkillBagSync,
                Pack(packet => new SkillBagSync(4, 25, SkillBagModify, new[] { skill }).Write(packet)));

            _connection.Drain();

            var changed = TakeSingle<SkillBagChangedEvent>();
            Assert.That(changed.WorldId, Is.EqualTo(4));
            Assert.That(changed.SyncType, Is.EqualTo(SkillBagSyncType.Modify));
            Assert.That(changed.DefaultSkillId, Is.EqualTo(25));
            Assert.That(changed.Skills.Single(),
                Is.EqualTo(new BagSkill(87, false, 3, 35, 2, 15, 1.5f, CastArea.None)), "1500 ms in the packet");
        }

        [TestCase(0, SkillBagSyncType.Initial)]
        [TestCase(1, SkillBagSyncType.Add)]
        [TestCase(2, SkillBagSyncType.Modify)]
        public void A_skill_bag_sync_reports_its_sync_type(byte syncType, SkillBagSyncType expected)
        {
            Subscribe<SkillBagChangedEvent>();
            _connection.Connect(Host, Port, true);
            Gate.Listener.OnReceived(Opcode.SkillBagSync,
                Pack(packet => new SkillBagSync(4, 25, syncType, Array.Empty<SkillSlot>()).Write(packet)));

            _connection.Drain();

            Assert.That(TakeSingle<SkillBagChangedEvent>().SyncType, Is.EqualTo(expected));
        }

        [Test]
        public void A_skill_bag_sync_reports_a_removed_skill_with_level_zero()
        {
            Subscribe<SkillBagChangedEvent>();
            _connection.Connect(Host, Port, true);
            var removed = new SkillSlot(87, 0, 0, 0, 0, 0, 0, new short[] { 0 });
            Gate.Listener.OnReceived(Opcode.SkillBagSync,
                Pack(packet => new SkillBagSync(4, 25, SkillBagModify, new[] { removed }).Write(packet)));

            _connection.Drain();

            var skill = TakeSingle<SkillBagChangedEvent>().Skills.Single();
            Assert.That(skill.Id, Is.EqualTo(87));
            Assert.That(skill.Level, Is.Zero);
        }

        [TestCaseSource(nameof(CastAreaCases))]
        public void A_skill_bag_sync_reports_the_area_in_meters_and_degrees(short[] range, CastArea expected)
        {
            Subscribe<SkillBagChangedEvent>();
            _connection.Connect(Host, Port, true);
            var skill = new SkillSlot(87, 1, 1, 0, 0, 0, 0, range);
            Gate.Listener.OnReceived(Opcode.SkillBagSync,
                Pack(packet => new SkillBagSync(4, 25, SkillBagModify, new[] { skill }).Write(packet)));

            _connection.Drain();

            Assert.That(TakeSingle<SkillBagChangedEvent>().Skills.Single().Area, Is.EqualTo(expected));
        }

        [Test]
        public void A_skill_upgrade_is_sent_as_the_skill_upgrade_packet_with_one_level()
        {
            _connection.Connect(Host, Port, true);

            _connection.Send(new UpgradeSkillCommand(87));

            var sent = Gate.Sent.Single();
            Assert.That(sent.Opcode, Is.EqualTo(Opcode.SkillUpgrade));
            Assert.That(sent.Payload, Is.EqualTo(new byte[] { 0x00, 0x57, 0x01 }));
        }

        [TestCase(CharacterStat.Strength, 0x19)]
        [TestCase(CharacterStat.Accuracy, 0x1A)]
        [TestCase(CharacterStat.Agility, 0x1B)]
        [TestCase(CharacterStat.Constitution, 0x1C)]
        [TestCase(CharacterStat.Spirit, 0x1D)]
        public void A_spent_stat_point_is_sent_as_an_attribute_reassign_of_one_point_to_the_stat(CharacterStat stat,
            byte attributeId)
        {
            _connection.Connect(Host, Port, true);

            _connection.Send(new SpendStatPointCommand(stat));

            var sent = Gate.Sent.Single();
            Assert.That(sent.Opcode, Is.EqualTo(Opcode.AttributeReassign));
            Assert.That(sent.Payload, Is.EqualTo(new byte[] { 0x01, 0x00, attributeId, 0x00, 0x00, 0x00, 0x01 }));
        }

        [TestCase(CharacterStat.Hp)]
        [TestCase(CharacterStat.MinAttack)]
        public void A_stat_point_spent_on_a_stat_that_is_not_a_base_stat_is_refused(CharacterStat stat)
        {
            Assert.That(() => new SpendStatPointCommand(stat), Throws.TypeOf<ArgumentOutOfRangeException>());
        }

        [Test]
        public void A_hotbar_slot_is_sent_as_a_begin_action_shortcut_with_the_slot_index_the_type_and_the_grid_id()
        {
            _connection.Connect(Host, Port, true);

            _connection.Send(new SetHotbarSlotCommand(4, 35, new HotbarSlot(HotbarSlotType.SailSkill, 475)));

            var sent = Gate.Sent.Single();
            Assert.That(sent.Opcode, Is.EqualTo(Opcode.BeginAction));
            var request = (ShortcutRequest)BeginActionRequest.Read(new PacketReader(sent.Payload));
            Assert.That(request.WorldId, Is.EqualTo(4));
            Assert.That(request.PacketId, Is.EqualTo(1));
            Assert.That(request.Index, Is.EqualTo(35));
            Assert.That(request.Type, Is.EqualTo(4));
            Assert.That(request.GridId, Is.EqualTo(475));
        }

        [TestCase(-1)]
        [TestCase(36)]
        public void A_hotbar_slot_outside_the_36_slots_is_refused(int index)
        {
            Assert.That(() => new SetHotbarSlotCommand(4, index, HotbarSlot.Empty),
                Throws.TypeOf<ArgumentOutOfRangeException>());
        }

        [Test]
        public void An_enter_map_reply_reports_the_36_hotbar_slots_in_index_order()
        {
            Subscribe<MapEnteredEvent>();
            _connection.Connect(Host, Port, true);
            var shortcuts = Enumerable.Repeat(new ShortcutSlot(0, 0), ShortcutSlot.Count).ToArray();
            shortcuts[0] = new ShortcutSlot(2, 475);
            shortcuts[13] = new ShortcutSlot(1, 7);
            shortcuts[35] = new ShortcutSlot(4, 33);
            Gate.Listener.OnReceived(Opcode.EnterMap,
                Pack(packet => BuildEnterMapReply(shortcuts: shortcuts).Write(packet)));

            _connection.Drain();

            var reported = TakeSingle<MapEnteredEvent>().HotbarSlots;
            Assert.That(reported, Has.Count.EqualTo(36));
            Assert.That(reported[0], Is.EqualTo(new HotbarSlot(HotbarSlotType.FightSkill, 475)));
            Assert.That(reported[13], Is.EqualTo(new HotbarSlot(HotbarSlotType.Item, 7)));
            Assert.That(reported[35], Is.EqualTo(new HotbarSlot(HotbarSlotType.SailSkill, 33)));
            Assert.That(reported.Where((_, index) => index is not (0 or 13 or 35)),
                Is.All.EqualTo(HotbarSlot.Empty));
        }

        [Test]
        public void An_attribute_sync_reports_the_skill_points_and_the_life_skill_points()
        {
            Subscribe<CharacterAttributesChangedEvent>();
            _connection.Connect(Host, Port, true);
            ReceiveAttributeSync(TaskSync, new CharacterAttribute(CharacterAttribute.SkillPoints, 7),
                new CharacterAttribute(CharacterAttribute.LifeSkillPoints, 3));

            _connection.Drain();

            Assert.That(TakeSingle<CharacterAttributesChangedEvent>().Attributes,
                Is.EqualTo(new ChangedAttributes { SkillPoints = 7, LifeSkillPoints = 3 }));
        }

        [Test]
        public void An_attribute_sync_reports_the_stat_points_the_fame_and_the_rebirth()
        {
            Subscribe<CharacterAttributesChangedEvent>();
            _connection.Connect(Host, Port, true);
            ReceiveAttributeSync(TaskSync, new CharacterAttribute(CharacterAttribute.StatPoints, 4),
                new CharacterAttribute(CharacterAttribute.Fame, 128),
                new CharacterAttribute(CharacterAttribute.RebirthLevel, 2),
                new CharacterAttribute(CharacterAttribute.RebirthExperience, 3_000_000_000));

            _connection.Drain();

            Assert.That(TakeSingle<CharacterAttributesChangedEvent>().Attributes,
                Is.EqualTo(new ChangedAttributes
                {
                    StatPoints = 4, Fame = 128, RebirthLevel = 2, RebirthExperience = 3_000_000_000,
                }));
        }

        [Test]
        public void An_attribute_sync_reports_the_stats_and_the_base_stats()
        {
            Subscribe<CharacterAttributesChangedEvent>();
            _connection.Connect(Host, Port, true);
            ReceiveAttributeSync(TaskSync, new CharacterAttribute(25, 60), new CharacterAttribute(27, 17),
                new CharacterAttribute(42, 900), new CharacterAttribute(46, 9), new CharacterAttribute(50, 48),
                new CharacterAttribute(52, 22), new CharacterAttribute(71, 4), new CharacterAttribute(72, 300));

            _connection.Drain();

            var attributes = TakeSingle<CharacterAttributesChangedEvent>().Attributes;
            Assert.That(attributes.Stats, Is.EquivalentTo(new Dictionary<CharacterStat, int>
            {
                [CharacterStat.Strength] = 60, [CharacterStat.Agility] = 17, [CharacterStat.AttackSpeed] = 900,
                [CharacterStat.PhysicalResist] = 9,
            }));
            Assert.That(attributes.BaseStats, Is.EquivalentTo(new Dictionary<CharacterStat, int>
            {
                [CharacterStat.Strength] = 48, [CharacterStat.Agility] = 22, [CharacterStat.PhysicalResist] = 4,
            }));
        }

        [Test]
        public void An_appear_packet_reports_the_stats_of_the_character()
        {
            Subscribe<CharacterAppearedEvent>();
            _connection.Connect(Host, Port, true);
            var attributes = new[]
            {
                new CharacterAttribute(CharacterAttribute.StatPoints, 3),
                new CharacterAttribute(CharacterAttribute.Fame, 50),
                new CharacterAttribute(CharacterAttribute.RebirthLevel, 1),
                new CharacterAttribute(CharacterAttribute.RebirthExperience, 77),
                new CharacterAttribute(33, 198),
                new CharacterAttribute(58, 142),
            };
            Gate.Listener.OnReceived(Opcode.CharacterBeginSee,
                Pack(packet => BuildCrabBeginSee(attributes: attributes).Write(packet)));

            _connection.Drain();

            var character = TakeSingle<CharacterAppearedEvent>().Character;
            Assert.That(character.StatPoints, Is.EqualTo(3));
            Assert.That(character.Fame, Is.EqualTo(50));
            Assert.That(character.RebirthLevel, Is.EqualTo(1));
            Assert.That(character.RebirthExperience, Is.EqualTo(77));
            Assert.That(character.Stats,
                Is.EquivalentTo(new Dictionary<CharacterStat, int> { [CharacterStat.MinAttack] = 198 }));
            Assert.That(character.BaseStats,
                Is.EquivalentTo(new Dictionary<CharacterStat, int> { [CharacterStat.MinAttack] = 142 }));
        }

        [Test]
        public void An_appear_packet_with_no_stats_reports_empty_stats()
        {
            Subscribe<CharacterAppearedEvent>();
            _connection.Connect(Host, Port, true);
            Gate.Listener.OnReceived(Opcode.CharacterBeginSee, Pack(packet =>
                BuildCrabBeginSee(attributes: [new CharacterAttribute(CharacterAttribute.Level, 3)]).Write(packet)));

            _connection.Drain();

            var character = TakeSingle<CharacterAppearedEvent>().Character;
            Assert.That(character.Stats, Is.Empty);
            Assert.That(character.BaseStats, Is.Empty);
        }

        [Test]
        public void An_appear_packet_reports_the_skill_points_and_the_life_skill_points_of_the_character()
        {
            Subscribe<CharacterAppearedEvent>();
            _connection.Connect(Host, Port, true);
            var attributes = new[]
            {
                new CharacterAttribute(CharacterAttribute.SkillPoints, 12),
                new CharacterAttribute(CharacterAttribute.LifeSkillPoints, 4)
            };
            Gate.Listener.OnReceived(Opcode.CharacterBeginSee,
                Pack(packet => BuildCrabBeginSee(attributes: attributes).Write(packet)));

            _connection.Drain();

            var character = TakeSingle<CharacterAppearedEvent>().Character;
            Assert.That(character.SkillPoints, Is.EqualTo(12));
            Assert.That(character.LifeSkillPoints, Is.EqualTo(4));
        }

        [Test]
        public void An_appear_packet_reports_the_handle_of_the_character()
        {
            Subscribe<CharacterAppearedEvent>();
            _connection.Connect(Host, Port, true);
            Gate.Listener.OnReceived(Opcode.CharacterBeginSee, Pack(packet => BuildCrabBeginSee().Write(packet)));

            _connection.Drain();

            Assert.That(TakeSingle<CharacterAppearedEvent>().Character.Handle, Is.EqualTo(67108867));
        }

        [Test]
        public void An_enter_map_reply_on_land_names_the_character_as_the_main_character_and_has_no_ships()
        {
            Subscribe<MapEnteredEvent>();
            _connection.Connect(Host, Port, true);
            Gate.Listener.OnReceived(Opcode.EnterMap, Pack(packet => BuildEnterMapReply().Write(packet)));

            _connection.Drain();

            var entered = TakeSingle<MapEnteredEvent>();
            Assert.That(entered.MainCharacterId, Is.EqualTo(entered.Character.WorldId));
            Assert.That(entered.Ships, Is.Empty);
        }

        [Test]
        public void An_appear_packet_of_a_dock_reports_its_scene_event_without_the_state_bits()
        {
            Subscribe<CharacterAppearedEvent>();
            _connection.Connect(Host, Port, true);
            Gate.Listener.OnReceived(Opcode.CharacterBeginSee, Pack(packet => BuildCrabBeginSee(
                entityEvent: new EntityEvent(1, 1, 0x1002, "Docked")).Write(packet)));

            _connection.Drain();

            Assert.That(TakeSingle<CharacterAppearedEvent>().SceneEvent, Is.EqualTo(new SceneEvent(2, "Docked")));
        }

        [Test]
        public void A_captured_appear_packet_of_a_dock_reports_the_dock_scene_event()
        {
            Subscribe<CharacterAppearedEvent>();
            _connection.Connect(Host, Port, true);
            Gate.Listener.OnReceived(Opcode.CharacterBeginSee,
                new PacketReader(Fixtures.ReadPacket("berth-begin-see")));

            _connection.Drain();

            var appeared = TakeSingle<CharacterAppearedEvent>();
            Assert.That(appeared.SceneEvent?.Id, Is.EqualTo(2));
            Assert.That(appeared.Character.Position, Is.EqualTo(new Vector2(2250.65f, 2819.84f)));
        }

        [Test]
        public void A_captured_switch_appear_packet_of_a_launched_ship_reports_a_switch_with_the_ship_look()
        {
            Subscribe<CharacterAppearedEvent>();
            _connection.Connect(Host, Port, true);
            Gate.Listener.OnReceived(Opcode.CharacterBeginSee,
                new PacketReader(Fixtures.ReadPacket("boat-switch-begin-see")));

            _connection.Drain();

            var appeared = TakeSingle<CharacterAppearedEvent>();
            Assert.That(appeared.SeeType, Is.EqualTo(SeeType.Switch));
            Assert.That(appeared.Character.TypeId, Is.EqualTo(310));
            Assert.That(appeared.Character.ShipLook, Is.Not.Null);
            Assert.That(appeared.SceneEvent, Is.Null);
        }

        [Test]
        public void An_appear_packet_of_a_character_with_event_id_zero_reports_no_scene_event()
        {
            Subscribe<CharacterAppearedEvent>();
            _connection.Connect(Host, Port, true);
            Gate.Listener.OnReceived(Opcode.CharacterBeginSee, Pack(packet => BuildCrabBeginSee().Write(packet)));

            _connection.Drain();

            Assert.That(TakeSingle<CharacterAppearedEvent>().SceneEvent, Is.Null);
        }

        [Test]
        public void A_change_character_action_reports_the_new_main_character()
        {
            Subscribe<MainCharacterChangedEvent>();
            _connection.Connect(Host, Port, true);
            Gate.Listener.OnReceived(Opcode.NotiAction,
                Pack(packet => new ChangeCharacterNotice(PinnedWorldId, 42, ShipWorldId).Write(packet)));

            _connection.Drain();

            var changed = TakeSingle<MainCharacterChangedEvent>();
            Assert.That(changed.WorldId, Is.EqualTo(PinnedWorldId));
            Assert.That(changed.MainCharacterId, Is.EqualTo(ShipWorldId));
        }

        [TestCase(16, true)]
        [TestCase(1, false)]
        public void A_skill_pose_action_reports_the_rest_of_the_character(short pose, bool isResting)
        {
            Subscribe<CharacterRestChangedEvent>();
            _connection.Connect(Host, Port, true);
            Gate.Listener.OnReceived(Opcode.NotiAction,
                Pack(packet => new SkillPoseNotice(CrabWorldId, 42, 270, pose).Write(packet)));

            _connection.Drain();

            var changed = TakeSingle<CharacterRestChangedEvent>();
            Assert.That(changed.WorldId, Is.EqualTo(CrabWorldId));
            Assert.That(changed.Angle, Is.EqualTo(270));
            Assert.That(changed.IsResting, Is.EqualTo(isResting));
        }

        [Test]
        public void A_skill_state_removal_is_sent_as_a_begin_action_stop_state_with_the_state_id()
        {
            _connection.Connect(Host, Port, true);

            _connection.Send(new RemoveSkillStateCommand(PinnedT1WorldId, 43));

            var sent = Gate.Sent.Single();
            var request = BeginActionRequest.Read(new PacketReader(sent.Payload));
            Assert.That(sent.Opcode, Is.EqualTo(Opcode.BeginAction));
            Assert.That(request.WorldId, Is.EqualTo(PinnedT1WorldId));
            Assert.That(request.PacketId, Is.EqualTo(1));
            Assert.That(((StopStateRequest)request).StateId, Is.EqualTo(43));
        }

        [TestCase(true, 16)]
        [TestCase(false, 1)]
        public void A_rest_is_sent_as_a_begin_action_skill_pose_with_the_angle_and_the_pose(bool isResting,
            short pose)
        {
            _connection.Connect(Host, Port, true);

            _connection.Send(new RestCommand(PinnedT1WorldId, 270, isResting));

            var sent = Gate.Sent.Single();
            var request = BeginActionRequest.Read(new PacketReader(sent.Payload));
            Assert.That(sent.Opcode, Is.EqualTo(Opcode.BeginAction));
            Assert.That(request.WorldId, Is.EqualTo(PinnedT1WorldId));
            Assert.That(request.PacketId, Is.EqualTo(1));
            var rest = (SkillPoseRequest)request;
            Assert.That(rest.Angle, Is.EqualTo(270));
            Assert.That(rest.Pose, Is.EqualTo(pose));
        }

        [Test]
        public void An_appear_packet_with_a_seat_reports_the_character_in_rest_at_the_seat_angle()
        {
            Subscribe<CharacterAppearedEvent>();
            _connection.Connect(Host, Port, true);
            Gate.Listener.OnReceived(Opcode.CharacterBeginSee,
                Pack(packet => BuildCrabBeginSee(seat: new Face(180, 16)).Write(packet)));

            _connection.Drain();

            var character = TakeSingle<CharacterAppearedEvent>().Character;
            Assert.That(character.IsResting, Is.True);
            Assert.That(character.Angle, Is.EqualTo(180));
        }

        [Test]
        public void An_appear_packet_with_no_pose_reports_the_character_out_of_rest()
        {
            Subscribe<CharacterAppearedEvent>();
            _connection.Connect(Host, Port, true);
            Gate.Listener.OnReceived(Opcode.CharacterBeginSee, Pack(packet => BuildCrabBeginSee().Write(packet)));

            _connection.Drain();

            var character = TakeSingle<CharacterAppearedEvent>().Character;
            Assert.That(character.IsResting, Is.False);
            Assert.That(character.Angle, Is.EqualTo(90));
        }

        [Test]
        public void A_posture_is_sent_as_a_begin_action_lean_with_the_anchor_and_the_height_in_centimetres()
        {
            _connection.Connect(Host, Port, true);

            _connection.Send(new PostureCommand(PinnedT1WorldId,
                new CharacterPosture(30, 90, new System.Numerics.Vector2(2246.76f, 2826.75f), 3.504f)));

            var sent = Gate.Sent.Single();
            var request = BeginActionRequest.Read(new PacketReader(sent.Payload));
            Assert.That(sent.Opcode, Is.EqualTo(Opcode.BeginAction));
            Assert.That(request.WorldId, Is.EqualTo(PinnedT1WorldId));
            Assert.That(request.PacketId, Is.EqualTo(1));
            var lean = (LeanRequest)request;
            Assert.That(lean.Pose, Is.EqualTo(30));
            Assert.That(lean.Angle, Is.EqualTo(90));
            Assert.That(lean.Position, Is.EqualTo(new Point(224676, 282675)));
            Assert.That(lean.Height, Is.EqualTo(350));
        }

        [Test]
        public void A_lean_action_reports_the_posture_of_the_character_in_meters()
        {
            Subscribe<CharacterPostureChangedEvent>();
            _connection.Connect(Host, Port, true);
            Gate.Listener.OnReceived(Opcode.NotiAction, Pack(packet =>
                new LeanNotice(CrabWorldId, 42, 0, 31, 180, new Point(1100, 2050), 125).Write(packet)));

            _connection.Drain();

            var changed = TakeSingle<CharacterPostureChangedEvent>();
            Assert.That(changed.WorldId, Is.EqualTo(CrabWorldId));
            Assert.That(changed.Posture, Is.EqualTo(
                new CharacterPosture(31, 180, new System.Numerics.Vector2(11f, 20.5f), 1.25f)));
        }

        [Test]
        public void A_lean_action_with_a_state_that_is_not_0_reports_nothing()
        {
            Subscribe<CharacterPostureChangedEvent>();
            _connection.Connect(Host, Port, true);
            Gate.Listener.OnReceived(Opcode.NotiAction, Pack(packet =>
                new LeanNotice(CrabWorldId, 42, 1, 0, 0, default, 0).Write(packet)));

            _connection.Drain();

            Assert.That(_delivered.OfType<CharacterPostureChangedEvent>(), Is.Empty);
        }

        [Test]
        public void An_appear_packet_with_a_lean_reports_the_character_in_its_posture()
        {
            Subscribe<CharacterAppearedEvent>();
            _connection.Connect(Host, Port, true);
            Gate.Listener.OnReceived(Opcode.CharacterBeginSee, Pack(packet =>
                BuildCrabBeginSee(lean: new LeanInfo(0, 30, 270, new Point(1100, 2050), 350)).Write(packet)));

            _connection.Drain();

            var character = TakeSingle<CharacterAppearedEvent>().Character;
            Assert.That(character.Posture, Is.EqualTo(
                new CharacterPosture(30, 270, new System.Numerics.Vector2(11f, 20.5f), 3.5f)));
            Assert.That(character.IsResting, Is.False);
        }

        [Test]
        public void An_appear_packet_with_no_pose_reports_no_posture()
        {
            Subscribe<CharacterAppearedEvent>();
            _connection.Connect(Host, Port, true);
            Gate.Listener.OnReceived(Opcode.CharacterBeginSee, Pack(packet => BuildCrabBeginSee().Write(packet)));

            _connection.Drain();

            Assert.That(TakeSingle<CharacterAppearedEvent>().Character.Posture, Is.Null);
        }

        [TestCase(BerthList.LaunchList, DockListType.Launch)]
        [TestCase(BerthList.TradeList, DockListType.Trade)]
        [TestCase(BerthList.UpgradeList, DockListType.Upgrade)]
        public void A_dock_list_reports_the_npc_the_list_type_and_the_ship_names(byte listType,
            DockListType expected)
        {
            Subscribe<DockListShownEvent>();
            _connection.Connect(Host, Port, true);
            Gate.Listener.OnReceived(Opcode.BerthList,
                Pack(packet => new BerthList(NpcWorldId, listType, new[] { "Swordfish" }).Write(packet)));

            _connection.Drain();

            var shown = TakeSingle<DockListShownEvent>();
            Assert.That(shown.NpcId, Is.EqualTo(NpcWorldId));
            Assert.That(shown.ListType, Is.EqualTo(expected));
            Assert.That(shown.Ships.Select(ship => ship.Name), Is.EqualTo(new[] { "Swordfish" }));
            Assert.That(shown.Ships.Single().State, Is.Null);
        }

        [TestCase(FullWidthColon, "Good", DockShipState.Ready)]
        [TestCase(FullWidthColon, "Worst", DockShipState.Damaged)]
        [TestCase(FullWidthColon, "Bad", DockShipState.LowFuel)]
        [TestCase(FullWidthColon, "Sunken", DockShipState.Sunk)]
        [TestCase(FullWidthColonLowByte, "Good", DockShipState.Ready)]
        public void A_launch_list_name_splits_into_the_ship_name_and_the_state_of_its_tag(int separator, string word,
            DockShipState expected)
        {
            var text = $"Swordfish  [Status{(char)separator}{word}]";

            Subscribe<DockListShownEvent>();
            _connection.Connect(Host, Port, true);
            Gate.Listener.OnReceived(Opcode.BerthList,
                Pack(packet => new BerthList(NpcWorldId, BerthList.LaunchList, new[] { text }).Write(packet)));

            _connection.Drain();

            var ship = TakeSingle<DockListShownEvent>().Ships.Single();
            Assert.That(ship.Name, Is.EqualTo("Swordfish"));
            Assert.That(ship.State, Is.EqualTo(expected));
        }

        [Test]
        public void A_launch_list_name_with_an_unknown_tag_keeps_its_whole_text_and_has_no_state()
        {
            Subscribe<DockListShownEvent>();
            _connection.Connect(Host, Port, true);
            Gate.Listener.OnReceived(Opcode.BerthList,
                Pack(packet => new BerthList(NpcWorldId, BerthList.LaunchList, new[] { "Swordfish  [Etat: Bon]" })
                    .Write(packet)));

            _connection.Drain();

            var ship = TakeSingle<DockListShownEvent>().Ships.Single();
            Assert.That(ship.Name, Is.EqualTo("Swordfish  [Etat: Bon]"));
            Assert.That(ship.State, Is.Null);
        }

        [Test]
        public void A_ship_launch_is_sent_as_the_npc_id_and_the_ship_index()
        {
            _connection.Connect(Host, Port, true);

            _connection.Send(new LaunchShipCommand(NpcWorldId, 1));

            var sent = Gate.Sent.Single();
            Assert.That(sent.Opcode, Is.EqualTo(Opcode.BoatLaunch));
            Assert.That(sent.Payload, Is.EqualTo(new byte[] { 0, 0, 0, 42, 1 }));
        }

        [TestCase(DockListType.Repair, 3)]
        [TestCase(DockListType.Salvage, 4)]
        [TestCase(DockListType.Supply, 5)]
        [TestCase(DockListType.Upgrade, 6)]
        public void A_dock_ship_select_is_sent_as_the_npc_id_the_list_type_and_the_ship_index(DockListType listType,
            byte expectedType)
        {
            _connection.Connect(Host, Port, true);

            _connection.Send(new SelectDockShipCommand(NpcWorldId, listType, 2));

            var sent = Gate.Sent.Single();
            Assert.That(sent.Opcode, Is.EqualTo(Opcode.BoatSelect));
            Assert.That(sent.Payload, Is.EqualTo(new byte[] { 0, 0, 0, 42, expectedType, 2 }));
        }

        [TestCase(TradePage.BuyType)]
        [TestCase(TradePage.SaleType)]
        public void A_trade_page_opens_the_npc_shop_with_the_item_ids_of_each_page(byte tradeType)
        {
            Subscribe<NpcShopOpenedEvent>();
            _connection.Connect(Host, Port, true);
            Gate.Listener.OnReceived(Opcode.TradePage, Pack(packet => new TradePage(NpcWorldId, tradeType, 0,
            [
                new TradePageItems(TradePage.WeaponPage, [289]),
                new TradePageItems(TradePage.DefencePage, []),
                new TradePageItems(TradePage.OtherPage, [3000, TradePage.NoItem]),
                new TradePageItems(TradePage.SynthesisPage, [1847]),
            ]).Write(packet)));

            _connection.Drain();

            var opened = TakeSingle<NpcShopOpenedEvent>();
            Assert.That(opened.NpcId, Is.EqualTo(NpcWorldId));
            Assert.That(opened.Pages.Select(page => page.Kind), Is.EqualTo(new[]
            {
                NpcShopPageKind.Weapons, NpcShopPageKind.Armor, NpcShopPageKind.Other, NpcShopPageKind.Synthesis,
            }));
            Assert.That(opened.Pages[0].ItemIds, Is.EqualTo(new int?[] { 289 }));
            Assert.That(opened.Pages[1].ItemIds, Is.Empty);
            Assert.That(opened.Pages[2].ItemIds, Is.EqualTo(new int?[] { 3000, null }));
        }

        [Test]
        public void A_trade_page_drops_a_page_of_an_unknown_type()
        {
            Subscribe<NpcShopOpenedEvent>();
            _connection.Connect(Host, Port, true);
            Gate.Listener.OnReceived(Opcode.TradePage, Pack(packet => new TradePage(NpcWorldId, TradePage.BuyType, 0,
                [new TradePageItems(7, [289]), new TradePageItems(TradePage.OtherPage, [3000])]).Write(packet)));

            _connection.Drain();

            Assert.That(TakeSingle<NpcShopOpenedEvent>().Pages.Select(page => page.Kind),
                Is.EqualTo(new[] { NpcShopPageKind.Other }));
        }

        [Test]
        public void A_sea_trade_page_opens_the_sea_trade_with_the_ship_and_the_sale_and_purchase_lists()
        {
            Subscribe<NpcShopOpenedEvent>();
            Subscribe<SeaTradeOpenedEvent>();
            _connection.Connect(Host, Port, true);
            Gate.Listener.OnReceived(Opcode.TradePage, Pack(packet => new TradePage(NpcWorldId, TradePage.GoodsType,
                ShipWorldId,
                [
                    new TradePageItems(TradePage.WeaponPage, [4000, TradePage.NoItem],
                        [new TradeGoods(12, 310, 0), new TradeGoods(0, 0, 0)]),
                    new TradePageItems(TradePage.DefencePage, [4100], [new TradeGoods(0, 520, 2)]),
                ]).Write(packet)));

            _connection.Drain();

            var opened = TakeSingle<SeaTradeOpenedEvent>();
            Assert.That(opened.NpcId, Is.EqualTo(NpcWorldId));
            Assert.That(opened.ShipId, Is.EqualTo(ShipWorldId));
            Assert.That(opened.Items.Sale, Is.EqualTo(new[] { new SeaTradeItem(4000, 12, 310, 0), null }));
            Assert.That(opened.Items.Purchase, Is.EqualTo(new[] { new SeaTradeItem(4100, 0, 520, 2) }));
        }

        [Test]
        public void A_sea_trade_page_with_no_purchase_page_has_an_empty_purchase_list()
        {
            Subscribe<SeaTradeOpenedEvent>();
            _connection.Connect(Host, Port, true);
            Gate.Listener.OnReceived(Opcode.TradePage, Pack(packet => new TradePage(NpcWorldId, TradePage.GoodsType,
                ShipWorldId, [new TradePageItems(TradePage.WeaponPage, [4000], [new TradeGoods(1, 2, 0)])])
                .Write(packet)));

            _connection.Drain();

            Assert.That(TakeSingle<SeaTradeOpenedEvent>().Items.Purchase, Is.Empty);
        }

        [Test]
        public void All_trade_data_resets_the_sea_trade_items_of_the_npc()
        {
            Subscribe<SeaTradeItemsResetEvent>();
            _connection.Connect(Host, Port, true);
            Gate.Listener.OnReceived(Opcode.TradeAllData, Pack(packet => new TradePage(NpcWorldId,
                TradePage.GoodsType, 0,
                [
                    new TradePageItems(TradePage.WeaponPage, [4000], [new TradeGoods(30, 300, 0)]),
                    new TradePageItems(TradePage.DefencePage, [4100], [new TradeGoods(0, 500, 0)]),
                ]).Write(packet)));

            _connection.Drain();

            var reset = TakeSingle<SeaTradeItemsResetEvent>();
            Assert.That(reset.NpcId, Is.EqualTo(NpcWorldId));
            Assert.That(reset.Items.Sale, Is.EqualTo(new[] { new SeaTradeItem(4000, 30, 300, 0) }));
            Assert.That(reset.Items.Purchase, Is.EqualTo(new[] { new SeaTradeItem(4100, 0, 500, 0) }));
        }

        [Test]
        public void All_trade_data_of_an_npc_shop_type_is_dropped()
        {
            Subscribe<SeaTradeItemsResetEvent>();
            _connection.Connect(Host, Port, true);
            Gate.Listener.OnReceived(Opcode.TradeAllData, Pack(packet => new TradePage(NpcWorldId, TradePage.BuyType,
                0, [new TradePageItems(TradePage.WeaponPage, [289])]).Write(packet)));

            _connection.Drain();

            Assert.That(_delivered, Is.Empty);
        }

        [Test]
        public void Trade_data_changes_one_sea_trade_item_of_the_npc()
        {
            Subscribe<SeaTradeItemChangedEvent>();
            _connection.Connect(Host, Port, true);
            Gate.Listener.OnReceived(Opcode.TradeData,
                Pack(packet => new TradeData(NpcWorldId, 0, 2, 4000, 11, 315).Write(packet)));

            _connection.Drain();

            var changed = TakeSingle<SeaTradeItemChangedEvent>();
            Assert.That(changed.NpcId, Is.EqualTo(NpcWorldId));
            Assert.That(changed.List, Is.EqualTo(SeaTradeList.Sale));
            Assert.That(changed.Index, Is.EqualTo(2));
            Assert.That(changed.ItemId, Is.EqualTo(4000));
            Assert.That(changed.Stock, Is.EqualTo(11));
            Assert.That(changed.Price, Is.EqualTo(315));
        }

        [Test]
        public void Trade_data_of_an_unknown_page_is_dropped()
        {
            Subscribe<SeaTradeItemChangedEvent>();
            _connection.Connect(Host, Port, true);
            Gate.Listener.OnReceived(Opcode.TradeData,
                Pack(packet => new TradeData(NpcWorldId, 3, 2, 4000, 11, 315).Write(packet)));

            _connection.Drain();

            Assert.That(_delivered, Is.Empty);
        }

        [Test]
        public void A_trade_ship_pick_is_sent_as_the_bytes_of_the_legacy_boat_select()
        {
            _connection.Connect(Host, Port, true);

            _connection.Send(new SelectTradeShipCommand(NpcWorldId, 1));

            var sent = Gate.Sent.Single();
            Assert.That(sent.Opcode, Is.EqualTo(Opcode.RequestTrade));
            Assert.That(sent.Payload, Is.EqualTo(new byte[] { 0, 0, 0, 42, 0x01, 0x35, 4, 1 }));
        }

        [Test]
        public void A_sea_trade_buy_is_sent_as_the_bytes_of_the_legacy_goods_buy_on_the_sale_page()
        {
            _connection.Connect(Host, Port, true);

            _connection.Send(new BuySeaTradeItemCommand(NpcWorldId, 4, 1, 3, 9));

            var sent = Gate.Sent.Single();
            Assert.That(sent.Opcode, Is.EqualTo(Opcode.RequestTrade));
            Assert.That(sent.Payload, Is.EqualTo(new byte[] { 0, 0, 0, 42, 0x01, 0x35, 3, 0, 0, 0, 4, 0, 1, 3, 9 }));
        }

        [Test]
        public void A_cargo_item_sale_is_sent_as_the_bytes_of_the_legacy_goods_sale()
        {
            _connection.Connect(Host, Port, true);

            _connection.Send(new SellCargoItemCommand(NpcWorldId, 4, 2, 6));

            var sent = Gate.Sent.Single();
            Assert.That(sent.Opcode, Is.EqualTo(Opcode.RequestTrade));
            Assert.That(sent.Payload, Is.EqualTo(new byte[] { 0, 0, 0, 42, 0x01, 0x35, 2, 0, 0, 0, 4, 2, 6 }));
        }

        [TestCase(Opcode.BlackMarketExchangeData, true)]
        [TestCase(Opcode.ExchangeData, false)]
        public void Exchange_data_opens_the_black_market_with_the_exchanges_of_the_npc(ushort opcode,
            bool hasTimeValues)
        {
            Subscribe<BlackMarketOpenedEvent>();
            _connection.Connect(Host, Port, true);
            Gate.Listener.OnReceived(opcode, Pack(packet => new BlackMarketExchangeList(NpcWorldId,
                [new BlackTrade(3989, 3, 3100, 1, 5)]).Write(packet, hasTimeValues)));

            _connection.Drain();

            var opened = TakeSingle<BlackMarketOpenedEvent>();
            Assert.That(opened.NpcId, Is.EqualTo(NpcWorldId));
            Assert.That(opened.Exchanges,
                Is.EqualTo(new[] { new BlackMarketExchange(3989, 3, 3100, 1, hasTimeValues ? 5 : 0) }));
        }

        [Test]
        public void An_exchange_update_changes_the_black_market_exchanges_of_the_npc()
        {
            Subscribe<BlackMarketExchangesChangedEvent>();
            _connection.Connect(Host, Port, true);
            Gate.Listener.OnReceived(Opcode.BlackMarketExchangeUpdate, Pack(packet => new BlackMarketExchangeList(
                NpcWorldId, [new BlackTrade(1028, 2, 3457, 10, 7)]).Write(packet, true)));

            _connection.Drain();

            var changed = TakeSingle<BlackMarketExchangesChangedEvent>();
            Assert.That(changed.NpcId, Is.EqualTo(NpcWorldId));
            Assert.That(changed.Exchanges, Is.EqualTo(new[] { new BlackMarketExchange(1028, 2, 3457, 10, 7) }));
        }

        [Test]
        public void A_done_exchange_answer_reports_the_exchange()
        {
            Subscribe<BlackMarketExchangedEvent>();
            _connection.Connect(Host, Port, true);
            Gate.Listener.OnReceived(Opcode.BlackMarketExchangeAnswer,
                Pack(packet => new BlackMarketExchangeAnswer(new BlackTrade(3989, 3, 3100, 1, 0)).Write(packet)));

            _connection.Drain();

            Assert.That(TakeSingle<BlackMarketExchangedEvent>().Exchange,
                Is.EqualTo(new BlackMarketExchange(3989, 3, 3100, 1, 0)));
        }

        [Test]
        public void A_failed_exchange_answer_reports_the_failure()
        {
            Subscribe<BlackMarketExchangeFailedEvent>();
            _connection.Connect(Host, Port, true);
            Gate.Listener.OnReceived(Opcode.BlackMarketExchangeAnswer,
                Pack(packet => new BlackMarketExchangeAnswer(null).Write(packet)));

            _connection.Drain();

            Assert.That(TakeSingle<BlackMarketExchangeFailedEvent>(), Is.Not.Null);
        }

        [Test]
        public void A_black_market_exchange_is_sent_as_the_bytes_of_the_legacy_exchange_request()
        {
            _connection.Connect(Host, Port, true);

            _connection.Send(new ExchangeBlackMarketItemsCommand(NpcWorldId,
                new BlackMarketExchange(3989, 3, 3100, 1, 5), 2));

            var sent = Gate.Sent.Single();
            Assert.That(sent.Opcode, Is.EqualTo(Opcode.RequestTrade));
            Assert.That(sent.Payload, Is.EqualTo(new byte[]
            {
                0, 0, 0, 42, 0x00, 0x33, 0x00, 0x05, 0x0F, 0x95, 0x00, 0x03, 0x0C, 0x1C, 0x00, 0x01, 0x00, 0x02,
            }));
        }

        [Test]
        public void A_shop_item_buy_is_sent_as_the_bytes_of_the_legacy_buy()
        {
            _connection.Connect(Host, Port, true);

            _connection.Send(new BuyShopItemCommand(NpcWorldId, NpcShopPageKind.Other, 2, 7, 5));

            var sent = Gate.Sent.Single();
            Assert.That(sent.Opcode, Is.EqualTo(Opcode.RequestTrade));
            Assert.That(sent.Payload, Is.EqualTo(new byte[] { 0, 0, 0, 42, 0x01, 0x35, 1, 2, 2, 7, 5 }));
        }

        [Test]
        public void A_bag_item_sale_is_sent_as_the_bytes_of_the_legacy_sale()
        {
            _connection.Connect(Host, Port, true);

            _connection.Send(new SellBagItemCommand(NpcWorldId, 4, 12));

            var sent = Gate.Sent.Single();
            Assert.That(sent.Opcode, Is.EqualTo(Opcode.RequestTrade));
            Assert.That(sent.Payload, Is.EqualTo(new byte[] { 0, 0, 0, 42, 0x01, 0x35, 0, 4, 12 }));
        }

        [Test]
        public void A_ship_info_request_is_sent_with_no_body()
        {
            _connection.Connect(Host, Port, true);

            _connection.Send(new RequestShipInfoCommand());

            var sent = Gate.Sent.Single();
            Assert.That(sent.Opcode, Is.EqualTo(Opcode.BoatInfoRequest));
            Assert.That(sent.Payload, Is.Empty);
        }

        [Test]
        public void A_ship_info_reports_the_names_and_the_stats_of_the_ship()
        {
            Subscribe<ShipInfoReceivedEvent>();
            _connection.Connect(Host, Port, true);
            Gate.Listener.OnReceived(Opcode.BoatInfo,
                Pack(packet => new OpenPKO.Legacy.Protocol.Messages.Boats.BoatInfo(ShipWorldId, "Swordfish", "Galley",
                    "Fast", "Argent", 3, new BoatInfoPart(0, 16, "Hull"), null, null, null,
                    new BoatInfoPart(1, 0, "Gun"), new BoatInfoPart(0, 0, "None"),
                    new BoatInfoStats(100, 10, 20, 30, 40, 50, 60, 70, 80, 90, 5, 1200, 32)).Write(packet)));

            _connection.Drain();

            var info = TakeSingle<ShipInfoReceivedEvent>().Info;
            Assert.That(info.ShipId, Is.EqualTo(ShipWorldId));
            Assert.That(info.Name, Is.EqualTo("Swordfish"));
            Assert.That(info.ShipTypeName, Is.EqualTo("Galley"));
            Assert.That(info.MinAttack, Is.EqualTo(10));
            Assert.That(info.MaxAttack, Is.EqualTo(20));
            Assert.That(info.Speed, Is.EqualTo(50));
            Assert.That(info.AttackRange, Is.EqualTo(60));
            Assert.That(info.Defense, Is.EqualTo(70));
            Assert.That(info.FiringSpeed, Is.EqualTo(1200));
            Assert.That(info.CargoCapacity, Is.EqualTo(32));
        }

        [Test]
        public void A_ship_info_captured_from_the_server_reports_the_stats_of_the_ship()
        {
            Subscribe<ShipInfoReceivedEvent>();
            _connection.Connect(Host, Port, true);
            Gate.Listener.OnReceived(Opcode.BoatInfo, new PacketReader(Convert.FromHexString(CapturedShipInfoBytes)));

            _connection.Drain();

            var info = TakeSingle<ShipInfoReceivedEvent>().Info;
            Assert.That(info.ShipId, Is.EqualTo(0xB0002F8A));
            Assert.That(info.Name, Is.EqualTo("Probe6"));
            Assert.That(info.ShipTypeName, Is.EqualTo("Swordfish"));
            Assert.That(info.MinAttack, Is.EqualTo(202));
            Assert.That(info.MaxAttack, Is.EqualTo(303));
            Assert.That(info.Speed, Is.EqualTo(450));
            Assert.That(info.AttackRange, Is.Zero);
            Assert.That(info.Defense, Is.EqualTo(88));
            Assert.That(info.FiringSpeed, Is.EqualTo(100));
            Assert.That(info.CargoCapacity, Is.EqualTo(24));
        }

        [Test]
        public void A_ship_build_start_reports_the_ship_the_parts_and_the_stats_of_the_ship_under_construction()
        {
            Subscribe<ShipBuildStartedEvent>();
            _connection.Connect(Host, Port, true);
            Gate.Listener.OnReceived(Opcode.BoatCreateInfo, Pack(packet => BuildShipUnderConstruction().Write(packet)));

            _connection.Drain();

            var build = TakeSingle<ShipBuildStartedEvent>().Build;
            Assert.That(build.ShipTypeName, Is.EqualTo("Galley"));
            Assert.That(build.HullName, Is.EqualTo("Hull"));
            Assert.That(build.Bow, Is.EqualTo(new ShipBuildPart(1, "Bow")));
            Assert.That(build.Engine, Is.EqualTo(new ShipBuildPart(2, "Eng")));
            Assert.That(build.Cannon, Is.EqualTo(new ShipBuildPart(3, "Gun")));
            Assert.That(build.Component, Is.EqualTo(new ShipBuildPart(0, "Net")));
            Assert.That(build.Stats,
                Is.EqualTo(new ShipBuildStats(100, 10, 20, 40, 50, 60, 70, 90, 5, 1200, 32)),
                "the durability and the fuel are the maximum values; the current values are the same");
        }

        [Test]
        public void A_ship_build_change_reports_the_ship_under_construction_after_the_part_change()
        {
            Subscribe<ShipBuildChangedEvent>();
            _connection.Connect(Host, Port, true);
            Gate.Listener.OnReceived(Opcode.BoatUpdateInfo, Pack(packet => BuildShipUnderConstruction().Write(packet)));

            _connection.Drain();

            var build = TakeSingle<ShipBuildChangedEvent>().Build;
            Assert.That(build.Cannon, Is.EqualTo(new ShipBuildPart(3, "Gun")));
            Assert.That(build.Stats.Cost, Is.EqualTo(100));
        }

        [Test]
        public void A_ship_build_start_captured_from_the_server_reports_the_first_option_of_each_part_and_the_cost()
        {
            Subscribe<ShipBuildStartedEvent>();
            _connection.Connect(Host, Port, true);
            Gate.Listener.OnReceived(Opcode.BoatCreateInfo,
                new PacketReader(Convert.FromHexString(CapturedShipBuildStartBytes)));

            _connection.Drain();

            var build = TakeSingle<ShipBuildStartedEvent>().Build;
            Assert.That(build.ShipTypeName, Is.EqualTo("Swordfish"));
            Assert.That(build.Bow, Is.EqualTo(new ShipBuildPart(0, "Light Battleship Bow")));
            Assert.That(build.Engine, Is.EqualTo(new ShipBuildPart(0, "Bio Thrash 100")));
            Assert.That(build.Cannon, Is.EqualTo(new ShipBuildPart(0, "OSM Penetrating Cannon")));
            Assert.That(build.Component, Is.EqualTo(new ShipBuildPart(0, "Fishing Net")));
            Assert.That(build.Stats,
                Is.EqualTo(new ShipBuildStats(29490, 202, 303, 4860, 450, 0, 88, 1200, 1, 100, 24)));
        }

        [Test]
        public void A_ship_build_change_captured_from_the_server_reports_the_parts_and_the_stats_after_the_change()
        {
            Subscribe<ShipBuildChangedEvent>();
            _connection.Connect(Host, Port, true);
            Gate.Listener.OnReceived(Opcode.BoatUpdateInfo,
                new PacketReader(Convert.FromHexString(CapturedShipBuildChangeBytes)));

            _connection.Drain();

            var build = TakeSingle<ShipBuildChangedEvent>().Build;
            Assert.That(build.ShipTypeName, Is.EqualTo("Swordfish"));
            Assert.That(build.HullName, Is.EqualTo("Bio Swordfish Hull"));
            Assert.That(build.Bow, Is.EqualTo(new ShipBuildPart(2, "Galley Bow")));
            Assert.That(build.Engine, Is.EqualTo(new ShipBuildPart(1, "Bio Thrash 110")));
            Assert.That(build.Cannon, Is.EqualTo(new ShipBuildPart(2, "OSM Devourer")));
            Assert.That(build.Component, Is.EqualTo(new ShipBuildPart(1, "Mechanical Arm")));
            Assert.That(build.Stats,
                Is.EqualTo(new ShipBuildStats(32632, 227, 341, 4860, 460, 0, 88, 1330, 1, 109, 24)));
        }

        [Test]
        public void A_ship_build_of_a_ship_with_fixed_parts_has_no_bow_and_no_engine()
        {
            Subscribe<ShipBuildStartedEvent>();
            _connection.Connect(Host, Port, true);
            Gate.Listener.OnReceived(Opcode.BoatCreateInfo,
                Pack(packet => new OpenPKO.Legacy.Protocol.Messages.Boats.BoatInfo(0, string.Empty, "Galley", "Fast",
                    "Argent", 3, new BoatInfoPart(0, 16, "Hull"), null, null, null, new BoatInfoPart(0, 0, "Gun"),
                    new BoatInfoPart(0, 0, "Net"),
                    new BoatInfoStats(100, 10, 20, 30, 40, 50, 60, 70, 80, 90, 5, 1200, 32)).Write(packet)));

            _connection.Drain();

            var build = TakeSingle<ShipBuildStartedEvent>().Build;
            Assert.That(build.Bow, Is.Null);
            Assert.That(build.Engine, Is.Null);
        }

        [Test]
        public void A_ship_build_is_sent_as_the_name_then_the_bow_the_engine_the_cannon_and_the_component_index()
        {
            _connection.Connect(Host, Port, true);

            _connection.Send(new BuildShipCommand("Pearl", 1, 0, -1, 2));

            var sent = Gate.Sent.Single();
            Assert.That(sent.Opcode, Is.EqualTo(Opcode.BoatCreate));
            Assert.That(sent.Payload,
                Is.EqualTo(new byte[] { 0, 6, (byte)'P', (byte)'e', (byte)'a', (byte)'r', (byte)'l', 0, 1, 0, 0xFF, 2 }));
        }

        [Test]
        public void A_ship_build_part_change_is_sent_as_the_bow_the_engine_the_cannon_and_the_component_index()
        {
            _connection.Connect(Host, Port, true);

            _connection.Send(new ChangeShipBuildCommand(2, 0, -1, 0));

            var sent = Gate.Sent.Single();
            Assert.That(sent.Opcode, Is.EqualTo(Opcode.BoatPartUpdate));
            Assert.That(sent.Payload, Is.EqualTo(new byte[] { 2, 0, 0xFF, 0 }));
        }

        [Test]
        public void A_ship_build_cancel_is_sent_with_no_body()
        {
            _connection.Connect(Host, Port, true);

            _connection.Send(new CancelShipBuildCommand());

            var sent = Gate.Sent.Single();
            Assert.That(sent.Opcode, Is.EqualTo(Opcode.BoatCancel));
            Assert.That(sent.Payload, Is.Empty);
        }

        private static OpenPKO.Legacy.Protocol.Messages.Boats.BoatInfo BuildShipUnderConstruction()
        {
            return new OpenPKO.Legacy.Protocol.Messages.Boats.BoatInfo(0, string.Empty, "Galley", "Fast", "Argent", 3,
                new BoatInfoPart(0, 16, "Hull"), new BoatInfoPart(1, 17, "Bow"), new BoatInfoPart(2, 18, "Eng"),
                new uint[] { 33, 0, 0, 0 }, new BoatInfoPart(3, 0, "Gun"), new BoatInfoPart(0, 0, "Net"),
                new BoatInfoStats(100, 10, 20, 30, 40, 50, 60, 70, 80, 90, 5, 1200, 32));
        }

        [Test]
        public void An_entity_event_trigger_is_sent_as_the_entity_id()
        {
            _connection.Connect(Host, Port, true);

            _connection.Send(new TriggerEntityEventCommand(DockWorldId));

            var sent = Gate.Sent.Single();
            Assert.That(sent.Opcode, Is.EqualTo(Opcode.EntityEvent));
            Assert.That(sent.Payload, Is.EqualTo(new byte[] { 0xB0, 0x00, 0x28, 0xD1 }));
        }

        [Test]
        public void A_query_relive_reports_a_revive_offer_with_the_server_text_and_the_offered_respawn()
        {
            Subscribe<ReviveOfferedEvent>();
            _connection.Connect(Host, Port, true);
            Gate.Listener.OnReceived(Opcode.QueryRelive,
                Pack(packet => new QueryRelive(PinnedWorldId, "Revive?", 2).Write(packet)));

            _connection.Drain();

            var offered = TakeSingle<ReviveOfferedEvent>();
            Assert.That(offered.WorldId, Is.EqualTo(PinnedWorldId));
            Assert.That(offered.Text, Is.EqualTo("Revive?"));
            Assert.That(offered.Choice, Is.EqualTo(RespawnChoice.InPlace));
        }

        [TestCase(RespawnChoice.Town, (byte)1)]
        [TestCase(RespawnChoice.InPlace, (byte)2)]
        [TestCase(RespawnChoice.InPlaceDeclined, (byte)3)]
        [TestCase(RespawnChoice.MapTown, (byte)4)]
        [TestCase(RespawnChoice.MapTownDeclined, (byte)5)]
        public void A_respawn_choice_is_sent_as_the_die_return_packet_with_the_relive_type(RespawnChoice choice,
            byte reliveType)
        {
            _connection.Connect(Host, Port, true);

            _connection.Send(new ChooseRespawnCommand(choice));

            var sent = Gate.Sent.Single();
            Assert.That(sent.Opcode, Is.EqualTo(Opcode.DieReturn));
            Assert.That(sent.Payload, Is.EqualTo(new[] { reliveType }));
        }

        [Test]
        public void A_regeneration_sync_reports_the_new_hp_and_nothing_else()
        {
            Subscribe<CharacterAttributesChangedEvent>();
            _connection.Connect(Host, Port, true);
            Gate.Listener.OnReceived(Opcode.AttributeSync, Unhex(PinnedRegenerationHex));

            _connection.Drain();

            var changed = TakeSingle<CharacterAttributesChangedEvent>();
            Assert.That(changed.WorldId, Is.EqualTo(PinnedWorldId));
            Assert.That(changed.Reason, Is.EqualTo(AttributeChangeReason.Regeneration));
            Assert.That(changed.Attributes, Is.EqualTo(new ChangedAttributes { Hp = 32 }));
        }

        [Test]
        public void A_level_up_sync_reports_the_vitals_and_the_experience_above_the_signed_range()
        {
            Subscribe<CharacterAttributesChangedEvent>();
            _connection.Connect(Host, Port, true);
            Gate.Listener.OnReceived(Opcode.AttributeSync, Unhex(PinnedLevelEightyHex));

            _connection.Drain();

            var changed = TakeSingle<CharacterAttributesChangedEvent>();
            Assert.That(changed.Reason, Is.EqualTo(AttributeChangeReason.Quest), "a GM experience grant");
            Assert.That(changed.Attributes with { Stats = null, BaseStats = null }, Is.EqualTo(new ChangedAttributes
            {
                Level = 80,
                Hp = 2115,
                MaxHp = 2115,
                Sp = 260,
                MaxSp = 260,
                Experience = 4_000_000_000,
                LevelThreshold = 3_924_326_032,
                NextLevelThreshold = 4_176_709_541,
                SkillPoints = 113,
                StatPoints = 250,
            }), "the server sends the thresholds of levels 99 and 100 with the level held at 80");
            Assert.That(changed.Attributes.Stats, Is.EquivalentTo(new Dictionary<CharacterStat, int>
            {
                [CharacterStat.Hp] = 2115, [CharacterStat.Sp] = 260, [CharacterStat.HitRate] = 168,
                [CharacterStat.DodgeRate] = 168, [CharacterStat.HpRecovery] = 25,
            }));
            Assert.That(changed.Attributes.BaseStats, Is.EquivalentTo(changed.Attributes.Stats));
        }

        [Test]
        public void A_job_change_sync_reports_the_job_index()
        {
            Subscribe<CharacterAttributesChangedEvent>();
            _connection.Connect(Host, Port, true);
            Gate.Listener.OnReceived(Opcode.AttributeSync, Unhex(PinnedSwordsmanHex));

            _connection.Drain();

            var attributes = TakeSingle<CharacterAttributesChangedEvent>().Attributes;
            Assert.That(attributes with { Stats = null, BaseStats = null },
                Is.EqualTo(new ChangedAttributes { Job = 1, MaxHp = 140 }));
            Assert.That(attributes.Stats, Is.EquivalentTo(new Dictionary<CharacterStat, int>
            {
                [CharacterStat.Hp] = 140, [CharacterStat.Defense] = 5, [CharacterStat.HpRecovery] = 3,
            }));
            Assert.That(attributes.BaseStats, Is.EquivalentTo(attributes.Stats));
        }

        [Test]
        public void A_move_speed_sync_reports_the_new_speed_in_meters_per_second()
        {
            Subscribe<CharacterAttributesChangedEvent>();
            _connection.Connect(Host, Port, true);
            Gate.Listener.OnReceived(Opcode.AttributeSync, Unhex(PinnedSpeedRaisedHex));

            _connection.Drain();

            var attributes = TakeSingle<CharacterAttributesChangedEvent>().Attributes;
            Assert.That(attributes with { Stats = null, BaseStats = null },
                Is.EqualTo(new ChangedAttributes { MoveSpeed = 6f }), "600 cm/s in the packet");
            Assert.That(attributes.Stats,
                Is.EquivalentTo(new Dictionary<CharacterStat, int> { [CharacterStat.MoveSpeed] = 600 }));
            Assert.That(attributes.BaseStats, Is.EquivalentTo(attributes.Stats));
        }

        [Test]
        public void An_attack_speed_sync_reports_the_time_of_one_attack()
        {
            Subscribe<CharacterAttributesChangedEvent>();
            _connection.Connect(Host, Port, true);
            ReceiveAttributeSync(TaskSync, new CharacterAttribute(CharacterAttribute.AttackSpeed, 1250));

            _connection.Drain();

            Assert.That(TakeSingle<CharacterAttributesChangedEvent>().Attributes with { Stats = null },
                Is.EqualTo(new ChangedAttributes { AttackTime = TimeSpan.FromMilliseconds(1250) }),
                "1250 ms in the packet");
        }

        [TestCase(0, AttributeChangeReason.Initial)]
        [TestCase(1, AttributeChangeReason.Equipment)]
        [TestCase(2, AttributeChangeReason.ItemUse)]
        [TestCase(3, AttributeChangeReason.Combat)]
        [TestCase(4, AttributeChangeReason.Quest)]
        [TestCase(5, AttributeChangeReason.Trade)]
        [TestCase(6, AttributeChangeReason.PointReassign)]
        [TestCase(7, AttributeChangeReason.SkillState)]
        [TestCase(8, AttributeChangeReason.Regeneration)]
        [TestCase(9, AttributeChangeReason.JobChange)]
        [TestCase(10, AttributeChangeReason.Correction)]
        public void An_attribute_sync_reports_the_reason_its_sync_type_names(byte syncType,
            AttributeChangeReason expected)
        {
            Subscribe<CharacterAttributesChangedEvent>();
            _connection.Connect(Host, Port, true);
            ReceiveAttributeSync(syncType, new CharacterAttribute(CharacterAttribute.Hp, 90));

            _connection.Drain();

            Assert.That(TakeSingle<CharacterAttributesChangedEvent>().Reason, Is.EqualTo(expected));
        }

        [Test]
        public void An_attribute_sync_with_no_attribute_the_client_knows_reports_nothing_and_is_logged()
        {
            Subscribe<CharacterAttributesChangedEvent>();
            _connection.Connect(Host, Port, true);
            ReceiveAttributeSync(TaskSync, new CharacterAttribute(TitleAttribute, 600));

            _connection.Drain();

            Assert.That(_delivered, Is.Empty);
            Assert.That(_log.Entries.Single().Level, Is.EqualTo(LogLevel.Info));
        }

        [Test]
        public void A_disappear_packet_reports_the_world_id_and_the_see_type()
        {
            Subscribe<CharacterDisappearedEvent>();
            _connection.Connect(Host, Port, true);
            Gate.Listener.OnReceived(Opcode.CharacterEndSee,
                Pack(packet => new CharacterEndSee(SeenSwitch, CrabWorldId).Write(packet)));

            _connection.Drain();

            var disappeared = TakeSingle<CharacterDisappearedEvent>();
            Assert.That(disappeared.WorldId, Is.EqualTo(CrabWorldId));
            Assert.That(disappeared.SeeType, Is.EqualTo(SeeType.Switch));
        }

        [Test]
        public void A_pinned_portal_reports_a_ground_item_with_its_scene_event_at_its_place_in_meters()
        {
            Subscribe<GroundItemAppearedEvent>();
            _connection.Connect(Host, Port, true);
            Gate.Listener.OnReceived(Opcode.ItemBeginSee, Unhex(PinnedPortalHex));

            _connection.Drain();

            var appeared = TakeSingle<GroundItemAppearedEvent>();
            Assert.That(appeared.WorldId, Is.EqualTo(0xB00028C4));
            Assert.That(appeared.Handle, Is.EqualTo(0x03000000));
            Assert.That(appeared.ItemId, Is.EqualTo(193));
            Assert.That(appeared.Position, Is.EqualTo(new Vector2(1786.14f, 2646.96f)));
            Assert.That(appeared.Angle, Is.EqualTo(-7575));
            Assert.That(appeared.SceneEvent, Is.EqualTo(new SceneEvent(1, string.Empty)));
        }

        [Test]
        public void A_dropped_item_reports_a_ground_item_with_no_scene_event()
        {
            Subscribe<GroundItemAppearedEvent>();
            _connection.Connect(Host, Port, true);
            Gate.Listener.OnReceived(Opcode.ItemBeginSee, Unhex(PinnedDroppedAppleHex));

            _connection.Drain();

            Assert.That(TakeSingle<GroundItemAppearedEvent>().SceneEvent, Is.Null);
        }

        [Test]
        public void A_dropped_item_reports_its_appear_type_its_source_and_its_count()
        {
            Subscribe<GroundItemAppearedEvent>();
            _connection.Connect(Host, Port, true);
            Gate.Listener.OnReceived(Opcode.ItemBeginSee, Unhex(PinnedDroppedAppleHex));

            _connection.Drain();

            var appeared = TakeSingle<GroundItemAppearedEvent>();
            Assert.That(appeared.AppearType, Is.EqualTo(GroundItemAppearType.Throw));
            Assert.That(appeared.SourceId, Is.EqualTo(0xB00027CA));
            Assert.That(appeared.Count, Is.EqualTo(3));
        }

        [Test]
        public void A_scene_event_id_with_an_entity_state_reports_the_event_record_id_only()
        {
            Subscribe<GroundItemAppearedEvent>();
            _connection.Connect(Host, Port, true);
            Gate.Listener.OnReceived(Opcode.ItemBeginSee, Unhex(PinnedPortalHex.Replace("020001000100", "021003000100")));

            _connection.Drain();

            Assert.That(TakeSingle<GroundItemAppearedEvent>().SceneEvent!.Id, Is.EqualTo(3));
        }

        [Test]
        public void A_pinned_item_end_reports_the_ground_item_gone()
        {
            Subscribe<GroundItemDisappearedEvent>();
            _connection.Connect(Host, Port, true);
            Gate.Listener.OnReceived(Opcode.ItemEndSee, Unhex("B00028C4"));

            _connection.Drain();

            Assert.That(TakeSingle<GroundItemDisappearedEvent>().WorldId, Is.EqualTo(0xB00028C4));
        }

        [Test]
        public void An_area_state_begin_with_no_states_reports_an_empty_cell_at_its_corner_in_meters()
        {
            Subscribe<AreaStatesChangedEvent>();
            _connection.Connect(Host, Port, true);
            Gate.Listener.OnReceived(Opcode.AreaStateBeginSee, Unhex("0457" + "0A2C" + "00"));

            _connection.Drain();

            var changed = TakeSingle<AreaStatesChangedEvent>();
            Assert.That(changed.CellCorner, Is.EqualTo(new Vector2(2222f, 5208f)));
            Assert.That(changed.StateIds, Is.Empty);
        }

        [Test]
        public void An_area_state_begin_skips_the_placeholder()
        {
            Subscribe<AreaStatesChangedEvent>();
            _connection.Connect(Host, Port, true);
            Gate.Listener.OnReceived(Opcode.AreaStateBeginSee,
                Unhex("0457" + "0A2C" + "02" + "00" + "02" + "03" + "0000000F" + "07"));

            _connection.Drain();

            Assert.That(TakeSingle<AreaStatesChangedEvent>().StateIds, Is.EqualTo(new[] { 2 }));
        }

        [Test]
        public void An_area_state_begin_with_many_states_reports_each_state_id_in_order()
        {
            Subscribe<AreaStatesChangedEvent>();
            _connection.Connect(Host, Port, true);
            Gate.Listener.OnReceived(Opcode.AreaStateBeginSee,
                Unhex("0010" + "0020" + "03" + "0C" + "01" + "0000000F" + "01" + "90" + "02" + "00000010" + "02"
                      + "0D" + "05" + "00000011" + "03"));

            _connection.Drain();

            var changed = TakeSingle<AreaStatesChangedEvent>();
            Assert.That(changed.CellCorner, Is.EqualTo(new Vector2(32f, 64f)));
            Assert.That(changed.StateIds, Is.EqualTo(new[] { 12, 144, 13 }));
        }

        [Test]
        public void An_area_state_end_reports_an_empty_cell_at_its_corner_in_meters()
        {
            Subscribe<AreaStatesChangedEvent>();
            _connection.Connect(Host, Port, true);
            Gate.Listener.OnReceived(Opcode.AreaStateEndSee, Unhex("0457" + "0A2C"));

            _connection.Drain();

            var changed = TakeSingle<AreaStatesChangedEvent>();
            Assert.That(changed.CellCorner, Is.EqualTo(new Vector2(2222f, 5208f)));
            Assert.That(changed.StateIds, Is.Empty);
        }

        [Test]
        public void A_scene_event_trigger_is_sent_as_a_begin_action_event_of_the_target()
        {
            _connection.Connect(Host, Port, true);

            _connection.Send(new TriggerSceneEventCommand(PinnedT1WorldId, 0xB00028C4, 0x03000000, 1));

            var sent = Gate.Sent.Single();
            var request = BeginActionRequest.Read(new PacketReader(sent.Payload));
            Assert.That(sent.Opcode, Is.EqualTo(Opcode.BeginAction));
            Assert.That(request.WorldId, Is.EqualTo(PinnedT1WorldId));
            Assert.That(request.PacketId, Is.EqualTo(1));
            var triggered = (EventRequest)request;
            Assert.That(triggered.TargetId, Is.EqualTo(0xB00028C4));
            Assert.That(triggered.TargetHandle, Is.EqualTo(0x03000000));
            Assert.That(triggered.EventId, Is.EqualTo(1));
        }

        [Test]
        public void A_pick_up_is_sent_as_a_begin_action_item_pick_with_the_world_id_and_the_handle_of_the_item()
        {
            _connection.Connect(Host, Port, true);

            _connection.Send(new PickUpItemCommand(PinnedT1WorldId, 0xB00027CA, 0x0300002A));

            var sent = Gate.Sent.Single();
            var request = BeginActionRequest.Read(new PacketReader(sent.Payload));
            Assert.That(sent.Opcode, Is.EqualTo(Opcode.BeginAction));
            Assert.That(request.WorldId, Is.EqualTo(PinnedT1WorldId));
            Assert.That(request.PacketId, Is.EqualTo(1));
            Assert.That(request.ActionType, Is.EqualTo(8));
            var picked = (ItemPickRequest)request;
            Assert.That(picked.ItemWorldId, Is.EqualTo(0xB00027CA));
            Assert.That(picked.ItemHandle, Is.EqualTo(0x0300002A));
        }

        [Test]
        public void A_party_invite_reports_the_inviter_id_and_name()
        {
            Subscribe<PartyInvitedEvent>();
            _connection.Connect(Host, Port, true);
            Gate.Listener.OnReceived(Opcode.PartyInvite,
                Pack(packet => new PartyInvite("Anne", 9, 1200).Write(packet)));

            _connection.Drain();

            var invited = TakeSingle<PartyInvitedEvent>();
            Assert.That(invited.InviterId, Is.EqualTo(9u));
            Assert.That(invited.InviterName, Is.EqualTo("Anne"));
        }

        [TestCase(1, PartyInviteEndReason.Busy)]
        [TestCase(2, PartyInviteEndReason.Timeout)]
        [TestCase(3, PartyInviteEndReason.InviterOffline)]
        [TestCase(4, PartyInviteEndReason.PartyFull)]
        [TestCase(5, PartyInviteEndReason.Cancelled)]
        public void A_party_invite_cancel_reports_the_inviter_id_and_each_reason(byte packetReason,
            PartyInviteEndReason expected)
        {
            Subscribe<PartyInviteEndedEvent>();
            _connection.Connect(Host, Port, true);
            Gate.Listener.OnReceived(Opcode.PartyInviteCancel,
                Pack(packet => new PartyInviteCancel(packetReason, 9).Write(packet)));

            _connection.Drain();

            var ended = TakeSingle<PartyInviteEndedEvent>();
            Assert.That(ended.InviterId, Is.EqualTo(9u));
            Assert.That(ended.Reason, Is.EqualTo(expected));
        }

        [Test]
        public void A_gm_list_reports_each_gm_with_its_online_state()
        {
            Subscribe<GmListReceivedEvent>();
            _connection.Connect(Host, Port, true);
            Gate.Listener.OnReceived(Opcode.GmInfo, Pack(packet => GmInfo.Started(
            [
                new GmInfoEntry(new GmInfoMember(7, "GM1", string.Empty, 2), 1),
                new GmInfoEntry(new GmInfoMember(9, "GM2", string.Empty, 3), 0),
            ]).Write(packet)));

            _connection.Drain();

            var received = TakeSingle<GmListReceivedEvent>();
            Assert.That(received.Members, Is.EqualTo(new[] { new GmListMember(7, "GM1", true), new GmListMember(9, "GM2", false) }));
        }

        [Test]
        public void A_gm_add_reports_a_logged_in_gm()
        {
            Subscribe<GmLoggedInEvent>();
            _connection.Connect(Host, Port, true);
            Gate.Listener.OnReceived(Opcode.GmInfo,
                Pack(packet => GmInfo.Added("GM", new GmInfoMember(7, "GM1", string.Empty, 2)).Write(packet)));

            _connection.Drain();

            Assert.That(TakeSingle<GmLoggedInEvent>().Member, Is.EqualTo(new GmListMember(7, "GM1", true)));
        }

        [Test]
        public void A_gm_delete_reports_the_logged_out_character_id()
        {
            Subscribe<GmLoggedOutEvent>();
            _connection.Connect(Host, Port, true);
            Gate.Listener.OnReceived(Opcode.GmInfo, Pack(packet => GmInfo.Changed(GmInfo.Delete, 7).Write(packet)));

            _connection.Drain();

            Assert.That(TakeSingle<GmLoggedOutEvent>().CharacterId, Is.EqualTo(7u));
        }

        [TestCase(GmInfo.Online, true)]
        [TestCase(GmInfo.Offline, false)]
        public void A_gm_online_or_offline_reports_the_online_state(byte kind, bool isOnline)
        {
            Subscribe<GmOnlineStateChangedEvent>();
            _connection.Connect(Host, Port, true);
            Gate.Listener.OnReceived(Opcode.GmInfo, Pack(packet => GmInfo.Changed(kind, 7).Write(packet)));

            _connection.Drain();

            var changed = TakeSingle<GmOnlineStateChangedEvent>();
            Assert.That(changed.CharacterId, Is.EqualTo(7u));
            Assert.That(changed.IsOnline, Is.EqualTo(isOnline));
        }

        [Test]
        public void An_accept_invite_is_sent_as_the_party_accept_packet_with_the_inviter_id()
        {
            _connection.Connect(Host, Port, true);

            _connection.Send(new AcceptInviteCommand(9));

            var sent = Gate.Sent.Single();
            Assert.That(sent.Opcode, Is.EqualTo(Opcode.PartyAccept));
            Assert.That(PartyAccept.Read(new PacketReader(sent.Payload)).InviterId, Is.EqualTo(9u));
        }

        [Test]
        public void A_decline_invite_is_sent_as_the_party_refuse_packet_with_the_inviter_id()
        {
            _connection.Connect(Host, Port, true);

            _connection.Send(new DeclineInviteCommand(9));

            var sent = Gate.Sent.Single();
            Assert.That(sent.Opcode, Is.EqualTo(Opcode.PartyRefuse));
            Assert.That(PartyRefuse.Read(new PacketReader(sent.Payload)).InviterId, Is.EqualTo(9u));
        }

        [Test]
        public void An_invite_to_party_is_sent_as_the_party_invite_request_with_the_invited_name()
        {
            _connection.Connect(Host, Port, true);

            _connection.Send(new InviteToPartyCommand("Anne"));

            var sent = Gate.Sent.Single();
            Assert.That(sent.Opcode, Is.EqualTo(Opcode.PartyInviteRequest));
            Assert.That(PartyInviteRequest.Read(new PacketReader(sent.Payload)).InvitedName, Is.EqualTo("Anne"));
        }

        [TestCase(FightKind.PartyFight, (byte)1)]
        [TestCase(FightKind.Duel, (byte)2)]
        public void A_fight_ask_is_sent_as_the_team_fight_ask_with_the_kind_and_the_target(FightKind kind, byte type)
        {
            _connection.Connect(Host, Port, true);

            _connection.Send(new FightAskCommand(kind, CrabWorldId, 67108867));

            var sent = Gate.Sent.Single();
            Assert.That(sent.Opcode, Is.EqualTo(Opcode.TeamFightAsk));
            Assert.That(sent.Payload, Is.EqualTo(new[] { type, 0xB0, 0x00, 0x28, 0xCA, 0x04, 0x00, 0x00, 0x03 }));
        }

        [Test]
        public void A_team_fight_ask_reports_a_fight_invite_with_the_name_level_class_fights_and_wins_of_each_side()
        {
            Subscribe<FightInvitedEvent>();
            _connection.Connect(Host, Port, true);
            Gate.Listener.OnReceived(Opcode.TeamFightAskNotice, Pack(packet => new TeamFightAskNotice(
                [new TeamFightMember("Barracuda", 45, "Champion", 30, 12)],
                [new TeamFightMember("Marlin", 100, "Herbalist", ushort.MaxValue, ushort.MaxValue)]).Write(packet)));

            _connection.Drain();

            var invited = TakeSingle<FightInvitedEvent>();
            Assert.That(invited.InviterSide, Is.EqualTo(new[] { new FightMember("Barracuda", 45, "Champion", 30, 12) }));
            Assert.That(invited.TargetSide,
                Is.EqualTo(new[] { new FightMember("Marlin", 100, "Herbalist", 65535, 65535) }));
        }

        [TestCase(3, 2)]
        [TestCase(5, 5)]
        public void A_team_fight_ask_puts_the_first_count_of_members_on_the_inviter_side(int inviterCount,
            int targetCount)
        {
            Subscribe<FightInvitedEvent>();
            _connection.Connect(Host, Port, true);
            Gate.Listener.OnReceived(Opcode.TeamFightAskNotice, Pack(packet =>
                new TeamFightAskNotice(BuildFightMembers("Inviter", inviterCount), BuildFightMembers("Target", targetCount))
                    .Write(packet)));

            _connection.Drain();

            var invited = TakeSingle<FightInvitedEvent>();
            Assert.That(invited.InviterSide.Select(member => member.Name),
                Is.EqualTo(Enumerable.Range(1, inviterCount).Select(index => $"Inviter{index}")));
            Assert.That(invited.TargetSide.Select(member => member.Name),
                Is.EqualTo(Enumerable.Range(1, targetCount).Select(index => $"Target{index}")));
        }

        [TestCase(true, (byte)1)]
        [TestCase(false, (byte)0)]
        public void A_fight_answer_is_sent_as_the_team_fight_answer_with_one_for_yes(bool isAccepted, byte answer)
        {
            _connection.Connect(Host, Port, true);

            _connection.Send(new FightAnswerCommand(isAccepted));

            var sent = Gate.Sent.Single();
            Assert.That(sent.Opcode, Is.EqualTo(Opcode.TeamFightAnswer));
            Assert.That(sent.Payload, Is.EqualTo(new[] { answer }));
        }

        [Test]
        public void A_repair_start_reports_the_repair_state_start()
        {
            Subscribe<ItemRepairStartedEvent>();
            _connection.Connect(Host, Port, true);
            Gate.Listener.OnReceived(Opcode.BeginItemRepair, Pack(packet => new BeginItemRepairNotice().Write(packet)));

            _connection.Drain();

            Assert.That(TakeSingle<ItemRepairStartedEvent>(), Is.Not.Null);
        }

        [Test]
        public void A_repair_price_reports_the_item_name_and_the_gold()
        {
            Subscribe<ItemRepairRequestedEvent>();
            _connection.Connect(Host, Port, true);
            Gate.Listener.OnReceived(Opcode.ItemRepairAskNotice,
                Pack(packet => new ItemRepairAskNotice("Short Sword", 1234).Write(packet)));

            _connection.Drain();

            Assert.That(TakeSingle<ItemRepairRequestedEvent>(), Is.EqualTo(new ItemRepairRequestedEvent("Short Sword", 1234)));
        }

        [Test]
        public void A_bag_item_repair_ask_is_sent_with_the_character_place_type_two_and_the_bag_slot()
        {
            _connection.Connect(Host, Port, true);

            _connection.Send(new RepairBagItemCommand(CrabWorldId, 67108867, 5));

            var sent = Gate.Sent.Single();
            Assert.That(sent.Opcode, Is.EqualTo(Opcode.ItemRepairAsk));
            Assert.That(sent.Payload,
                Is.EqualTo(new byte[] { 0xB0, 0x00, 0x28, 0xCA, 0x04, 0x00, 0x00, 0x03, 0x02, 0x05 }));
        }

        [Test]
        public void An_equipped_item_repair_ask_is_sent_with_place_type_one_and_the_link_id_of_the_slot()
        {
            _connection.Connect(Host, Port, true);

            _connection.Send(new RepairEquippedItemCommand(CrabWorldId, 67108867, EquipmentSlot.RightHand));

            var sent = Gate.Sent.Single();
            Assert.That(sent.Opcode, Is.EqualTo(Opcode.ItemRepairAsk));
            Assert.That(sent.Payload,
                Is.EqualTo(new byte[] { 0xB0, 0x00, 0x28, 0xCA, 0x04, 0x00, 0x00, 0x03, 0x01, 0x09 }));
        }

        [TestCase(true, (byte)1)]
        [TestCase(false, (byte)0)]
        public void A_repair_answer_is_sent_with_one_for_yes(bool isAccepted, byte answer)
        {
            _connection.Connect(Host, Port, true);

            _connection.Send(new AnswerItemRepairCommand(isAccepted));

            var sent = Gate.Sent.Single();
            Assert.That(sent.Opcode, Is.EqualTo(Opcode.ItemRepairAnswer));
            Assert.That(sent.Payload, Is.EqualTo(new[] { answer }));
        }

        [TestCase(Opcode.BeginItemForge, ForgeKind.Forge)]
        [TestCase(Opcode.BeginItemMilling, ForgeKind.Socket)]
        [TestCase(Opcode.BeginItemUnite, ForgeKind.Combine)]
        [TestCase(Opcode.BeginItemUpgrade, ForgeKind.Effectiveness)]
        [TestCase(Opcode.BeginItemPurify, ForgeKind.EquipmentUpgrade)]
        [TestCase(Opcode.BeginGetStone, ForgeKind.GemExtraction)]
        public void A_forge_start_opens_the_forge_of_its_kind(ushort opcode, ForgeKind kind)
        {
            Subscribe<ForgeOpenedEvent>();
            _connection.Connect(Host, Port, true);
            Gate.Listener.OnReceived(opcode, Pack(packet => new BeginForgeNotice().Write(packet)));

            _connection.Drain();

            Assert.That(TakeSingle<ForgeOpenedEvent>(), Is.EqualTo(new ForgeOpenedEvent(kind)));
        }

        [TestCase((byte)1, ForgeKind.Forge)]
        [TestCase((byte)3, ForgeKind.Socket)]
        [TestCase((byte)2, ForgeKind.Combine)]
        [TestCase((byte)5, ForgeKind.Effectiveness)]
        [TestCase((byte)7, ForgeKind.EquipmentUpgrade)]
        [TestCase((byte)9, ForgeKind.GemExtraction)]
        public void A_forge_cost_asks_for_the_gold_of_its_kind(byte type, ForgeKind kind)
        {
            Subscribe<ForgeCostAskedEvent>();
            _connection.Connect(Host, Port, true);
            Gate.Listener.OnReceived(Opcode.ItemForgeAskNotice,
                Pack(packet => new ItemForgeAskNotice(type, 500_000).Write(packet)));

            _connection.Drain();

            Assert.That(TakeSingle<ForgeCostAskedEvent>(), Is.EqualTo(new ForgeCostAskedEvent(kind, 500_000)));
        }

        [Test]
        public void A_forge_cost_of_an_unknown_type_reports_nothing_and_is_logged()
        {
            Subscribe<ForgeCostAskedEvent>();
            _connection.Connect(Host, Port, true);
            Gate.Listener.OnReceived(Opcode.ItemForgeAskNotice,
                Pack(packet => new ItemForgeAskNotice(8, 300).Write(packet)));

            _connection.Drain();

            Assert.That(_delivered, Is.Empty);
            Assert.That(_log.Entries.Single().Level, Is.EqualTo(LogLevel.Info));
        }

        [TestCase((byte)1, ForgeOutcome.Success)]
        [TestCase((byte)2, ForgeOutcome.Failure)]
        [TestCase((byte)0, ForgeOutcome.Unknown)]
        [TestCase((byte)3, ForgeOutcome.Unknown)]
        public void A_long_forge_answer_reports_the_character_the_kind_and_the_outcome(byte result,
            ForgeOutcome outcome)
        {
            Subscribe<ForgeFinishedEvent>();
            _connection.Connect(Host, Port, true);
            Gate.Listener.OnReceived(Opcode.ItemForgeAnswerNotice,
                Pack(packet => new ItemForgeAnswerNotice(CrabWorldId, 5, result).Write(packet)));

            _connection.Drain();

            Assert.That(TakeSingle<ForgeFinishedEvent>(),
                Is.EqualTo(new ForgeFinishedEvent(CrabWorldId, ForgeKind.Effectiveness, outcome)));
        }

        [Test]
        public void A_short_forge_answer_reports_a_rejection_of_its_kind()
        {
            Subscribe<ForgeRejectedEvent>();
            Subscribe<ForgeFinishedEvent>();
            _connection.Connect(Host, Port, true);
            Gate.Listener.OnReceived(Opcode.ItemForgeAnswerNotice,
                Pack(packet => ItemForgeAnswerNotice.Rejection(9).Write(packet)));

            _connection.Drain();

            Assert.That(TakeSingle<ForgeRejectedEvent>(),
                Is.EqualTo(new ForgeRejectedEvent(ForgeKind.GemExtraction)));
        }

        [Test]
        public void A_forge_answer_of_an_unknown_type_reports_nothing_and_is_logged()
        {
            Subscribe<ForgeFinishedEvent>();
            _connection.Connect(Host, Port, true);
            Gate.Listener.OnReceived(Opcode.ItemForgeAnswerNotice,
                Pack(packet => new ItemForgeAnswerNotice(CrabWorldId, 4, 1).Write(packet)));

            _connection.Drain();

            Assert.That(_delivered, Is.Empty);
            Assert.That(_log.Entries.Single().Level, Is.EqualTo(LogLevel.Info));
        }

        [Test]
        public void A_forge_ask_is_sent_as_sure_the_type_and_one_cell_of_count_one_for_each_bag_slot()
        {
            _connection.Connect(Host, Port, true);

            _connection.Send(new SubmitForgeItemsCommand(ForgeKind.Forge, [4, 7, 10]));

            var sent = Gate.Sent.Single();
            Assert.That(sent.Opcode, Is.EqualTo(Opcode.ItemForgeAsk));
            Assert.That(sent.Payload, Is.EqualTo(Convert.FromHexString("01" + "01" + "0001" + "0004" + "0001" + "0001" + "0007"
                                                           + "0001" + "0001" + "000A" + "0001" + "0000" + "0000")));
        }

        [TestCase(ForgeKind.Socket, "03")]
        [TestCase(ForgeKind.Combine, "02")]
        [TestCase(ForgeKind.Effectiveness, "05")]
        [TestCase(ForgeKind.EquipmentUpgrade, "07")]
        [TestCase(ForgeKind.GemExtraction, "09")]
        public void A_forge_ask_with_two_bag_slots_sends_three_empty_groups_after_them(ForgeKind kind,
            string type)
        {
            _connection.Connect(Host, Port, true);

            _connection.Send(new SubmitForgeItemsCommand(kind, [0, 31]));

            Assert.That(Gate.Sent.Single().Payload, Is.EqualTo(Convert.FromHexString("01" + type + "0001" + "0000" + "0001"
                                                                         + "0001" + "001F" + "0001" + "0000"
                                                                         + "0000" + "0000")));
        }

        [Test]
        public void A_forge_cancel_is_sent_as_the_ask_with_sure_zero()
        {
            _connection.Connect(Host, Port, true);

            _connection.Send(new CancelForgeCommand());

            var sent = Gate.Sent.Single();
            Assert.That(sent.Opcode, Is.EqualTo(Opcode.ItemForgeAsk));
            Assert.That(sent.Payload, Is.EqualTo(new byte[] { 0 }));
        }

        [TestCase(true, (byte)1)]
        [TestCase(false, (byte)0)]
        public void A_forge_answer_is_sent_with_one_for_yes(bool isAccepted, byte answer)
        {
            _connection.Connect(Host, Port, true);

            _connection.Send(new AnswerForgeCostCommand(isAccepted));

            var sent = Gate.Sent.Single();
            Assert.That(sent.Opcode, Is.EqualTo(Opcode.ItemForgeAnswer));
            Assert.That(sent.Payload, Is.EqualTo(new[] { answer }));
        }

        [TestCase(0, CraftSkill.Manufacturing)]
        [TestCase(1, CraftSkill.Analyze)]
        [TestCase(2, CraftSkill.Crafting)]
        [TestCase(3, CraftSkill.Cooking)]
        public void A_life_skill_start_opens_the_craft_window_of_its_type(int type, CraftSkill skill)
        {
            Subscribe<CraftWindowOpenedEvent>();
            _connection.Connect(Host, Port, true);
            Gate.Listener.OnReceived(Opcode.BeginLifeSkill,
                Pack(packet => new BeginLifeSkillNotice(type).Write(packet)));

            _connection.Drain();

            Assert.That(TakeSingle<CraftWindowOpenedEvent>(), Is.EqualTo(new CraftWindowOpenedEvent(skill)));
        }

        [Test]
        public void A_life_skill_start_of_an_unknown_type_reports_nothing_and_is_logged()
        {
            Subscribe<CraftWindowOpenedEvent>();
            _connection.Connect(Host, Port, true);
            Gate.Listener.OnReceived(Opcode.BeginLifeSkill,
                Pack(packet => new BeginLifeSkillNotice(4).Write(packet)));

            _connection.Drain();

            Assert.That(_delivered, Is.Empty);
            Assert.That(_log.Entries.Single().Level, Is.EqualTo(LogLevel.Info));
        }

        [Test]
        public void A_life_skill_run_with_a_run_time_starts_the_run_for_that_many_seconds()
        {
            Subscribe<CraftRunStartedEvent>();
            _connection.Connect(Host, Port, true);
            Gate.Listener.OnReceived(Opcode.LifeSkillAnswerNotice,
                Pack(packet => new LifeSkillAnswerNotice(1, 12, "48213").Write(packet)));

            _connection.Drain();

            Assert.That(TakeSingle<CraftRunStartedEvent>(),
                Is.EqualTo(new CraftRunStartedEvent(CraftSkill.Analyze, TimeSpan.FromSeconds(12), "48213")));
        }

        [TestCase((short)0)]
        [TestCase((short)-1)]
        public void A_life_skill_run_with_no_run_time_is_a_rejection(short runTime)
        {
            Subscribe<CraftRunStartedEvent>();
            Subscribe<CraftRunRejectedEvent>();
            _connection.Connect(Host, Port, true);
            Gate.Listener.OnReceived(Opcode.LifeSkillAnswerNotice,
                Pack(packet => new LifeSkillAnswerNotice(0, runTime, string.Empty).Write(packet)));

            _connection.Drain();

            Assert.That(TakeSingle<CraftRunRejectedEvent>(),
                Is.EqualTo(new CraftRunRejectedEvent(CraftSkill.Manufacturing)));
        }

        [Test]
        public void A_life_skill_result_with_a_bag_slot_reports_the_product_and_the_text()
        {
            Subscribe<CraftFinishedEvent>();
            _connection.Connect(Host, Port, true);
            Gate.Listener.OnReceived(Opcode.LifeSkillAskNotice,
                Pack(packet => new LifeSkillAskNotice(0, 0, "11").Write(packet)));

            _connection.Drain();

            Assert.That(TakeSingle<CraftFinishedEvent>(),
                Is.EqualTo(new CraftFinishedEvent(CraftSkill.Manufacturing, 0, "11")));
        }

        [Test]
        public void A_life_skill_result_of_minus_one_reports_no_product()
        {
            Subscribe<CraftFinishedEvent>();
            _connection.Connect(Host, Port, true);
            Gate.Listener.OnReceived(Opcode.LifeSkillAskNotice,
                Pack(packet => new LifeSkillAskNotice(2, -1, "1,2,3").Write(packet)));

            _connection.Drain();

            Assert.That(TakeSingle<CraftFinishedEvent>(),
                Is.EqualTo(new CraftFinishedEvent(CraftSkill.Crafting, null, "1,2,3")));
        }

        [Test]
        public void A_life_skill_result_of_an_unknown_type_reports_nothing_and_is_logged()
        {
            Subscribe<CraftFinishedEvent>();
            _connection.Connect(Host, Port, true);
            Gate.Listener.OnReceived(Opcode.LifeSkillAskNotice,
                Pack(packet => new LifeSkillAskNotice(7, 3, "5").Write(packet)));

            _connection.Drain();

            Assert.That(_delivered, Is.Empty);
            Assert.That(_log.Entries.Single().Level, Is.EqualTo(LogLevel.Info));
        }

        [Test]
        public void A_manufacturing_start_is_sent_as_the_type_the_npc_and_six_bag_slots_with_minus_one_for_empty()
        {
            _connection.Connect(Host, Port, true);

            _connection.Send(new StartCraftCommand(CraftSkill.Manufacturing, 0x2C,
                [3, 0, 12, null, 7, 31]));

            var sent = Gate.Sent.Single();
            Assert.That(sent.Opcode, Is.EqualTo(Opcode.LifeSkillAnswer));
            Assert.That(sent.Payload, Is.EqualTo(Convert.FromHexString("00000000" + "0000002C" + "0003" + "0000"
                                                                      + "000C" + "FFFF" + "0007" + "001F")));
        }

        [Test]
        public void An_analyze_start_is_sent_with_four_bag_slots()
        {
            _connection.Connect(Host, Port, true);

            _connection.Send(new StartCraftCommand(CraftSkill.Analyze, 0x2C, [3, 0, 12, 5]));

            Assert.That(Gate.Sent.Single().Payload, Is.EqualTo(Convert.FromHexString("00000001" + "0000002C" + "0003"
                                                                                     + "0000" + "000C" + "0005")));
        }

        [TestCase(CraftSkill.Crafting, "00000002", "0001")]
        [TestCase(CraftSkill.Cooking, "00000003", "0000")]
        public void A_crafting_or_cooking_start_ends_with_the_short_of_the_original(CraftSkill skill, string type,
            string answer)
        {
            _connection.Connect(Host, Port, true);

            _connection.Send(new StartCraftCommand(skill, 0x2C, [0, 1, 2, 3, 4, 5]));

            Assert.That(Gate.Sent.Single().Payload, Is.EqualTo(Convert.FromHexString(type + "0000002C" + "0000"
                + "0001" + "0002" + "0003" + "0004" + "0005" + answer)));
        }

        [Test]
        public void A_manufacturing_finish_is_sent_as_the_ask_with_the_start_layout()
        {
            _connection.Connect(Host, Port, true);

            _connection.Send(new FinishCraftCommand(CraftSkill.Manufacturing, 0x2C, [3, 0, 12, null, 7, 31],
                null));

            var sent = Gate.Sent.Single();
            Assert.That(sent.Opcode, Is.EqualTo(Opcode.LifeSkillAsk));
            Assert.That(sent.Payload, Is.EqualTo(Convert.FromHexString("00000000" + "0000002C" + "0003" + "0000"
                                                                      + "000C" + "FFFF" + "0007" + "001F")));
        }

        [TestCase(CraftSkill.Crafting, "00000002", 0, "0000")]
        [TestCase(CraftSkill.Cooking, "00000003", 100, "0064")]
        public void A_crafting_or_cooking_finish_ends_with_the_answer(CraftSkill skill, string type, int answer,
            string answerBytes)
        {
            _connection.Connect(Host, Port, true);

            _connection.Send(new FinishCraftCommand(skill, 0x2C, [0, 1, 2, 3, 4, 5], answer));

            Assert.That(Gate.Sent.Single().Payload, Is.EqualTo(Convert.FromHexString(type + "0000002C" + "0000"
                + "0001" + "0002" + "0003" + "0004" + "0005" + answerBytes)));
        }

        [Test]
        public void A_craft_unlock_is_sent_as_the_forge_can_action_with_the_short_zero()
        {
            _connection.Connect(Host, Port, true);

            _connection.Send(new UnlockCraftCommand());

            var sent = Gate.Sent.Single();
            Assert.That(sent.Opcode, Is.EqualTo(Opcode.ItemForgeCanAction));
            Assert.That(sent.Payload, Is.EqualTo(new byte[] { 0, 0 }));
        }

        [Test]
        public void A_stall_setup_is_sent_as_the_name_and_the_grid_price_count_and_bag_slot_of_each_item()
        {
            _connection.Connect(Host, Port, true);

            _connection.Send(new SetUpStallCommand("Potions",
                [new SetUpStallItem(0, 5, 20, 120), new SetUpStallItem(4, 12, 1, 45000)]));

            var sent = Gate.Sent.Single();
            Assert.That(sent.Opcode, Is.EqualTo(Opcode.StallAllData));
            Assert.That(sent.Payload, Is.EqualTo(Convert.FromHexString("0008" + "506F74696F6E7300" + "02"
                                                                       + "00" + "00000078" + "14" + "05"
                                                                       + "04" + "0000AFC8" + "01" + "0C")));
        }

        [Test]
        public void A_stall_view_buy_and_close_are_sent_with_the_seller_the_grid_the_count_and_the_bag_slot()
        {
            _connection.Connect(Host, Port, true);

            _connection.Send(new ViewStallCommand(CrabWorldId));
            _connection.Send(new BuyStallItemCommand(CrabWorldId, 4, 3, 11));
            _connection.Send(new CloseStallCommand());

            Assert.That(Gate.Sent.Select(sent => sent.Opcode),
                Is.EqualTo(new[] { Opcode.StallOpen, Opcode.StallBuy, Opcode.StallClose }));
            Assert.That(Gate.Sent[0].Payload, Is.EqualTo(Convert.FromHexString("B00028CA")));
            Assert.That(Gate.Sent[1].Payload, Is.EqualTo(Convert.FromHexString("B00028CA" + "04" + "03" + "0B")));
            Assert.That(Gate.Sent[2].Payload, Is.Empty);
        }

        [Test]
        public void A_stall_data_notice_reports_the_stall_with_each_item_its_slot_count_and_unit_price()
        {
            Subscribe<StallShownEvent>();
            _connection.Connect(Host, Port, true);
            Gate.Listener.OnReceived(Opcode.StallAllDataNotice, Pack(packet => new StallAllDataNotice(CrabWorldId,
                "Fresh fruit", [
                    StallGoodsData.Goods(4, 45000, 1, new ItemGrid(1440, 0, 0, 1, [12000, 15000], [3, 5], 4, true, true,
                        1767225600, null, 0x1234, 77, null)),
                    StallGoodsData.BoatDeed(17, 3988, 1, 29490, new CharacterTradeBoat("Gull", 6, 3, 120, 900, 1000, 80,
                        100, 10, 20, 5, 400, 900, 2, 10, 50000)),
                ]).Write(packet)));

            _connection.Drain();

            var shown = TakeSingle<StallShownEvent>();
            var noStats = new Dictionary<CharacterStat, float>();
            Assert.That(shown.SellerId, Is.EqualTo(CrabWorldId));
            Assert.That(shown.Name, Is.EqualTo("Fresh fruit"));
            Assert.That(shown.Items.Select(item => item with { Item = item.Item with { InstanceStats = noStats } }),
                Is.EqualTo(new[]
                {
                    new StallItem(4, 1, 45000,
                        new BagItem(1440, 0, 1, 240, 300, 3, 5, 4, true, true, false, 1767225600, 0x1234, 77, noStats,
                            12_000, 15_000)),
                    new StallItem(17, 1, 29490,
                        new BagItem(3988, 0, 1, 0, 0, 0, 0, 0, true, true, false, 0, 0, 0, noStats)),
                }));
        }

        [Test]
        public void A_stall_delete_goods_notice_reports_the_sold_count_of_the_slot()
        {
            Subscribe<StallItemSoldEvent>();
            _connection.Connect(Host, Port, true);
            Gate.Listener.OnReceived(Opcode.StallDeleteGoods,
                Pack(packet => new StallDeleteGoodsNotice(CrabWorldId, 4, 2).Write(packet)));

            _connection.Drain();

            Assert.That(TakeSingle<StallItemSoldEvent>(), Is.EqualTo(new StallItemSoldEvent(CrabWorldId, 4, 2)));
        }

        [Test]
        public void A_stall_start_notice_reports_the_opened_stall_of_the_seller()
        {
            Subscribe<StallOpenedEvent>();
            _connection.Connect(Host, Port, true);
            Gate.Listener.OnReceived(Opcode.StallStart,
                Pack(packet => new StallStartNotice(CrabWorldId).Write(packet)));

            _connection.Drain();

            Assert.That(TakeSingle<StallOpenedEvent>(), Is.EqualTo(new StallOpenedEvent(CrabWorldId)));
        }

        [Test]
        public void An_offline_mode_start_is_sent_with_no_body()
        {
            _connection.Connect(Host, Port, true);

            _connection.Send(new StartOfflineModeCommand());

            var sent = Gate.Sent.Single();
            Assert.That(sent.Opcode, Is.EqualTo(Opcode.OfflineMode));
            Assert.That(sent.Payload, Is.Empty);
        }

        [Test]
        public void A_gate_disconnect_notice_for_offline_mode_reports_that_offline_mode_started()
        {
            Subscribe<OfflineModeStartedEvent>();
            _connection.Connect(Host, Port, true);
            Gate.Listener.OnReceived(Opcode.GateDisconnect, new PacketReader(Convert.FromHexString("FFFFFFDF")));

            _connection.Drain();

            Assert.That(TakeSingle<OfflineModeStartedEvent>(), Is.EqualTo(new OfflineModeStartedEvent()));
        }

        [Test]
        public void A_gate_disconnect_notice_for_another_reason_reports_nothing()
        {
            Subscribe<OfflineModeStartedEvent>();
            _connection.Connect(Host, Port, true);
            Gate.Listener.OnReceived(Opcode.GateDisconnect, new PacketReader(Convert.FromHexString("FFFFFFFE")));

            _connection.Drain();

            Assert.That(_delivered, Is.Empty);
        }

        [Test]
        public void A_stall_close_notice_reports_the_closed_stall_of_the_seller()
        {
            Subscribe<StallClosedEvent>();
            _connection.Connect(Host, Port, true);
            Gate.Listener.OnReceived(Opcode.StallCloseNotice,
                Pack(packet => new StallCloseNotice(CrabWorldId).Write(packet)));

            _connection.Drain();

            Assert.That(TakeSingle<StallClosedEvent>(), Is.EqualTo(new StallClosedEvent(CrabWorldId)));
        }

        [Test]
        public void A_stall_name_notice_reports_the_new_stall_name_of_the_character()
        {
            Subscribe<StallNameChangedEvent>();
            _connection.Connect(Host, Port, true);
            Gate.Listener.OnReceived(Opcode.StallName,
                Pack(packet => new StallNameNotice(CrabWorldId, "Fresh fruit").Write(packet)));

            _connection.Drain();

            Assert.That(TakeSingle<StallNameChangedEvent>(),
                Is.EqualTo(new StallNameChangedEvent(CrabWorldId, "Fresh fruit")));
        }

        [TestCase(CharacterTradeType.Character, TradeKind.Character)]
        [TestCase(CharacterTradeType.Boat, TradeKind.Ship)]
        public void A_trade_request_notice_reports_the_kind_and_the_requester(byte type, TradeKind kind)
        {
            Subscribe<TradeRequestedEvent>();
            _connection.Connect(Host, Port, true);
            Gate.Listener.OnReceived(Opcode.CharacterTrade,
                Pack(packet => new CharacterTradeRequestNotice(type, CrabWorldId).Write(packet)));

            _connection.Drain();

            Assert.That(TakeSingle<TradeRequestedEvent>(), Is.EqualTo(new TradeRequestedEvent(kind, CrabWorldId)));
        }

        [Test]
        public void A_trade_page_notice_reports_the_start_of_a_trade_with_the_requester_and_the_acceptor()
        {
            Subscribe<TradeStartedEvent>();
            _connection.Connect(Host, Port, true);
            Gate.Listener.OnReceived(Opcode.CharacterTrade, Pack(packet =>
                new CharacterTradePageNotice(CharacterTradeType.Character, ShipWorldId, CrabWorldId).Write(packet)));

            _connection.Drain();

            Assert.That(TakeSingle<TradeStartedEvent>(),
                Is.EqualTo(new TradeStartedEvent(TradeKind.Character, CrabWorldId, ShipWorldId)));
        }

        [Test]
        public void A_trade_cancel_notice_reports_the_player_who_cancels()
        {
            Subscribe<TradeCancelledEvent>();
            _connection.Connect(Host, Port, true);
            Gate.Listener.OnReceived(Opcode.CharacterTrade,
                Pack(packet => new CharacterTradeCancelNotice(CrabWorldId).Write(packet)));

            _connection.Drain();

            Assert.That(TakeSingle<TradeCancelledEvent>(), Is.EqualTo(new TradeCancelledEvent(CrabWorldId)));
        }

        [Test]
        public void A_trade_item_notice_to_the_trade_reports_the_item_with_its_instance_data()
        {
            Subscribe<TradeItemAddedEvent>();
            _connection.Connect(Host, Port, true);
            Gate.Listener.OnReceived(Opcode.CharacterTrade, Pack(packet => CharacterTradeItemNotice.ToTrade(CrabWorldId,
                4, 17, 1, new ItemGrid(1440, 0, 0, 1, [12000, 15000], [3, 5], 4, true, true, 1767225600, null,
                    0x1234, 77, [
                        new ItemInstanceAttribute(ItemInstanceAttribute.Strength, 3),
                        new ItemInstanceAttribute(ItemInstanceAttribute.Agility, 2),
                        new ItemInstanceAttribute(0, 0), new ItemInstanceAttribute(0, 0),
                        new ItemInstanceAttribute(0, 0),
                    ])).Write(packet)));

            _connection.Drain();

            var added = TakeSingle<TradeItemAddedEvent>();
            var noStats = new Dictionary<CharacterStat, float>();
            Assert.That(added with { Item = added.Item with { InstanceStats = noStats } },
                Is.EqualTo(new TradeItemAddedEvent(CrabWorldId, 17, 4,
                    new BagItem(1440, 0, 1, 240, 300, 3, 5, 4, true, true, false, 1767225600, 0x1234, 77, noStats,
                            12_000, 15_000))));
            Assert.That(added.Item.InstanceStats, Is.EquivalentTo(new Dictionary<CharacterStat, float>
            {
                [CharacterStat.Strength] = 3,
                [CharacterStat.Agility] = 2,
            }));
        }

        [Test]
        public void A_trade_item_notice_of_a_ship_deed_reports_the_deed_with_no_instance_data()
        {
            Subscribe<TradeItemAddedEvent>();
            _connection.Connect(Host, Port, true);
            Gate.Listener.OnReceived(Opcode.CharacterTrade, Pack(packet => CharacterTradeItemNotice.BoatToTrade(
                CrabWorldId, 3988, 9, 0, 1, new CharacterTradeBoat("Gull", 6, 3, 120, 900, 1000, 80, 100, 10, 20, 5,
                    400, 900, 2, 10, 50000)).Write(packet)));

            _connection.Drain();

            var added = TakeSingle<TradeItemAddedEvent>();
            var noStats = new Dictionary<CharacterStat, float>();
            Assert.That(added with { Item = added.Item with { InstanceStats = noStats } },
                Is.EqualTo(new TradeItemAddedEvent(CrabWorldId, 0, 9,
                    new BagItem(3988, 0, 1, 0, 0, 0, 0, 0, true, true, false, 0, 0, 0, noStats))));
            Assert.That(added.Item.InstanceStats, Is.Empty);
        }

        [Test]
        public void A_trade_item_notice_of_a_ship_deed_with_no_boat_data_still_reports_the_deed()
        {
            Subscribe<TradeItemAddedEvent>();
            _connection.Connect(Host, Port, true);
            Gate.Listener.OnReceived(Opcode.CharacterTrade, Pack(packet =>
                CharacterTradeItemNotice.BoatToTrade(CrabWorldId, 3988, 9, 2, 1, null).Write(packet)));

            _connection.Drain();

            var added = TakeSingle<TradeItemAddedEvent>();
            Assert.That(added.Item.ItemId, Is.EqualTo(3988));
            Assert.That(added.TradeSlot, Is.EqualTo(2));
        }

        [Test]
        public void A_trade_item_notice_to_the_bag_reports_the_removed_item()
        {
            Subscribe<TradeItemRemovedEvent>();
            _connection.Connect(Host, Port, true);
            Gate.Listener.OnReceived(Opcode.CharacterTrade,
                Pack(packet => CharacterTradeItemNotice.ToBag(CrabWorldId, 4, 17, 1).Write(packet)));

            _connection.Drain();

            Assert.That(TakeSingle<TradeItemRemovedEvent>(), Is.EqualTo(new TradeItemRemovedEvent(CrabWorldId, 17, 4)));
        }

        [Test]
        public void A_trade_money_notice_in_gold_reports_the_gold_of_the_side()
        {
            Subscribe<TradeGoldChangedEvent>();
            _connection.Connect(Host, Port, true);
            Gate.Listener.OnReceived(Opcode.CharacterTrade, Pack(packet =>
                new CharacterTradeMoneyNotice(CrabWorldId, 3000000000, CharacterTradeCurrency.Gold).Write(packet)));

            _connection.Drain();

            Assert.That(TakeSingle<TradeGoldChangedEvent>(),
                Is.EqualTo(new TradeGoldChangedEvent(CrabWorldId, 3000000000)));
        }

        [Test]
        public void A_trade_money_notice_in_imp_reports_nothing_and_is_logged()
        {
            Subscribe<TradeGoldChangedEvent>();
            _connection.Connect(Host, Port, true);
            Gate.Listener.OnReceived(Opcode.CharacterTrade, Pack(packet =>
                new CharacterTradeMoneyNotice(CrabWorldId, 500, CharacterTradeCurrency.Imp).Write(packet)));

            _connection.Drain();

            Assert.That(_delivered, Is.Empty);
            Assert.That(_log.Entries.Single().Level, Is.EqualTo(LogLevel.Info));
        }

        [Test]
        public void A_trade_lock_notice_and_a_trade_confirm_notice_report_the_player_who_locks_or_confirms()
        {
            Subscribe<TradeLockedEvent>();
            Subscribe<TradeConfirmedEvent>();
            _connection.Connect(Host, Port, true);
            Gate.Listener.OnReceived(Opcode.CharacterTrade,
                Pack(packet => new CharacterTradeValidateDataNotice(CrabWorldId).Write(packet)));
            Gate.Listener.OnReceived(Opcode.CharacterTrade,
                Pack(packet => new CharacterTradeValidateNotice(ShipWorldId).Write(packet)));

            _connection.Drain();

            Assert.That(_delivered,
                Is.EqualTo(new object[] { new TradeLockedEvent(CrabWorldId), new TradeConfirmedEvent(ShipWorldId) }));
        }

        [TestCase(CharacterTradeResultNotice.Success, true)]
        [TestCase(CharacterTradeResultNotice.Failure, false)]
        [TestCase((byte)0, false)]
        public void A_trade_result_notice_reports_the_success_only_for_the_success_value(byte result, bool isSuccessful)
        {
            Subscribe<TradeFinishedEvent>();
            _connection.Connect(Host, Port, true);
            Gate.Listener.OnReceived(Opcode.CharacterTrade,
                Pack(packet => new CharacterTradeResultNotice(result).Write(packet)));

            _connection.Drain();

            Assert.That(TakeSingle<TradeFinishedEvent>(), Is.EqualTo(new TradeFinishedEvent(isSuccessful)));
        }

        [Test]
        public void A_trade_notice_of_an_unknown_trade_type_reports_nothing_and_is_logged()
        {
            Subscribe<TradeRequestedEvent>();
            _connection.Connect(Host, Port, true);
            Gate.Listener.OnReceived(Opcode.CharacterTrade,
                Pack(packet => new CharacterTradeRequestNotice(7, CrabWorldId).Write(packet)));

            _connection.Drain();

            Assert.That(_delivered, Is.Empty);
            Assert.That(_log.Entries.Single().Level, Is.EqualTo(LogLevel.Info));
        }

        [Test]
        public void A_trade_request_is_sent_with_the_trade_type_and_the_world_id_of_the_target()
        {
            _connection.Connect(Host, Port, true);

            _connection.Send(new RequestTradeCommand(TradeKind.Character, CrabWorldId));

            var sent = Gate.Sent.Single();
            Assert.That(sent.Opcode, Is.EqualTo(Opcode.CharacterTradeRequest));
            Assert.That(sent.Payload, Is.EqualTo(Convert.FromHexString("00" + "B00028CA")));
        }

        [Test]
        public void A_trade_accept_is_sent_with_the_trade_type_and_the_world_id_of_the_requester()
        {
            _connection.Connect(Host, Port, true);

            _connection.Send(new AcceptTradeCommand(TradeKind.Character, CrabWorldId));

            var sent = Gate.Sent.Single();
            Assert.That(sent.Opcode, Is.EqualTo(Opcode.CharacterTradeAccept));
            Assert.That(sent.Payload, Is.EqualTo(Convert.FromHexString("00" + "B00028CA")));
        }

        [Test]
        public void A_trade_cancel_is_sent_with_the_trade_type_and_the_world_id_of_the_other_player()
        {
            _connection.Connect(Host, Port, true);

            _connection.Send(new CancelTradeCommand(TradeKind.Ship, CrabWorldId));

            var sent = Gate.Sent.Single();
            Assert.That(sent.Opcode, Is.EqualTo(Opcode.CharacterTradeCancel));
            Assert.That(sent.Payload, Is.EqualTo(Convert.FromHexString("01" + "B00028CA")));
        }

        [Test]
        public void A_trade_item_put_is_sent_as_the_item_to_trade_operation_with_the_trade_slot_the_bag_slot_and_the_count()
        {
            _connection.Connect(Host, Port, true);

            _connection.Send(new PutTradeItemCommand(TradeKind.Character, CrabWorldId, 17, 5, 99));

            var sent = Gate.Sent.Single();
            Assert.That(sent.Opcode, Is.EqualTo(Opcode.CharacterTradeItem));
            Assert.That(sent.Payload, Is.EqualTo(Convert.FromHexString("00" + "B00028CA" + "04" + "11" + "05" + "63")));
        }

        [Test]
        public void A_trade_item_put_of_more_than_a_byte_sends_the_largest_count_of_a_byte()
        {
            _connection.Connect(Host, Port, true);

            _connection.Send(new PutTradeItemCommand(TradeKind.Character, CrabWorldId, 0, 5, 300));

            Assert.That(Gate.Sent.Single().Payload[^1], Is.EqualTo(0xFF));
        }

        [Test]
        public void A_trade_item_take_is_sent_as_the_item_to_bag_operation_with_no_count()
        {
            _connection.Connect(Host, Port, true);

            _connection.Send(new TakeTradeItemCommand(TradeKind.Character, CrabWorldId, 17, 5));

            var sent = Gate.Sent.Single();
            Assert.That(sent.Opcode, Is.EqualTo(Opcode.CharacterTradeItem));
            Assert.That(sent.Payload, Is.EqualTo(Convert.FromHexString("00" + "B00028CA" + "03" + "11" + "05" + "00")));
        }

        [Test]
        public void A_trade_gold_is_sent_as_the_money_to_trade_operation_in_gold()
        {
            _connection.Connect(Host, Port, true);

            _connection.Send(new SetTradeGoldCommand(TradeKind.Character, CrabWorldId, 1500000));

            var sent = Gate.Sent.Single();
            Assert.That(sent.Opcode, Is.EqualTo(Opcode.CharacterTradeMoney));
            Assert.That(sent.Payload, Is.EqualTo(Convert.FromHexString("00" + "B00028CA" + "06" + "00" + "0016E360")));
        }

        [Test]
        public void A_trade_lock_and_a_trade_confirm_are_sent_with_the_trade_type_and_the_other_player()
        {
            _connection.Connect(Host, Port, true);

            _connection.Send(new LockTradeCommand(TradeKind.Character, CrabWorldId));
            _connection.Send(new ConfirmTradeCommand(TradeKind.Character, CrabWorldId));

            Assert.That(Gate.Sent.Select(sent => sent.Opcode),
                Is.EqualTo(new[] { Opcode.CharacterTradeValidateData, Opcode.CharacterTradeValidate }));
            Assert.That(Gate.Sent.Select(sent => sent.Payload),
                Is.All.EqualTo(Convert.FromHexString("00" + "B00028CA")));
        }

        private static TeamFightMember[] BuildFightMembers(string prefix, int count)
        {
            return Enumerable.Range(1, count)
                .Select(index => new TeamFightMember($"{prefix}{index}", 40, "Champion", 0, 0))
                .ToArray();
        }

        [Test]
        public void A_leave_party_is_sent_as_the_party_leave_packet_with_no_body()
        {
            _connection.Connect(Host, Port, true);

            _connection.Send(new LeavePartyCommand());

            var sent = Gate.Sent.Single();
            Assert.That(sent.Opcode, Is.EqualTo(Opcode.PartyLeave));
            Assert.That(sent.Payload, Is.Empty);
        }

        [Test]
        public void A_kick_party_member_is_sent_as_the_party_kick_packet_with_the_member_id()
        {
            _connection.Connect(Host, Port, true);

            _connection.Send(new KickPartyMemberCommand(12));

            var sent = Gate.Sent.Single();
            Assert.That(sent.Opcode, Is.EqualTo(Opcode.PartyKick));
            Assert.That(PartyKick.Read(new PacketReader(sent.Payload)).MemberId, Is.EqualTo(12u));
        }

        [Test]
        public void A_say_is_sent_as_the_say_packet_with_the_text()
        {
            _connection.Connect(Host, Port, true);

            _connection.Send(new SendLocalMessageCommand("&make 1,1"));

            var sent = Gate.Sent.Single();
            Assert.That(sent.Opcode, Is.EqualTo(Opcode.Say));
            Assert.That(SayRequest.Read(new PacketReader(sent.Payload)).Text, Is.EqualTo("&make 1,1"));
        }

        [Test]
        public void A_say_notice_reports_a_local_message_with_the_speaker_world_id_and_the_text()
        {
            Subscribe<LocalMessageReceivedEvent>();
            _connection.Connect(Host, Port, true);
            Gate.Listener.OnReceived(Opcode.SayNotice, Unhex("0000002A" + "0006" + "48656C6C6F" + "00" + "FF56BDFC"));

            _connection.Drain();

            Assert.That(TakeSingle<LocalMessageReceivedEvent>(),
                Is.EqualTo(new LocalMessageReceivedEvent(NpcWorldId, "Hello")));
        }

        [Test]
        public void A_say_notice_that_ends_after_the_text_reports_the_local_message()
        {
            Subscribe<LocalMessageReceivedEvent>();
            _connection.Connect(Host, Port, true);
            Gate.Listener.OnReceived(Opcode.SayNotice, Unhex("0000002A" + "0006" + "48656C6C6F" + "00"));

            _connection.Drain();

            Assert.That(TakeSingle<LocalMessageReceivedEvent>().Text, Is.EqualTo("Hello"));
        }

        [Test]
        public void A_say_notice_reads_each_99_emoticon_as_the_21_emoticon()
        {
            Subscribe<LocalMessageReceivedEvent>();
            _connection.Connect(Host, Port, true);
            Gate.Listener.OnReceived(Opcode.SayNotice,
                Pack(packet => new SayNotice(NpcWorldId, "#99 hi #99", null).Write(packet)));

            _connection.Drain();

            Assert.That(TakeSingle<LocalMessageReceivedEvent>().Text, Is.EqualTo("#21 hi #21"));
        }

        [TestCase("***0", 0)]
        [TestCase("***7", 7)]
        [TestCase("***50", 50)]
        public void A_say_notice_with_a_mood_text_reports_the_mood_and_no_local_message(string text, int mood)
        {
            Subscribe<MoodShownEvent>();
            Subscribe<LocalMessageReceivedEvent>();
            _connection.Connect(Host, Port, true);
            Gate.Listener.OnReceived(Opcode.SayNotice,
                Pack(packet => new SayNotice(NpcWorldId, text, null).Write(packet)));

            _connection.Drain();

            Assert.That(TakeSingle<MoodShownEvent>(), Is.EqualTo(new MoodShownEvent(NpcWorldId, mood)));
        }

        [TestCase("***51")]
        [TestCase("***07")]
        [TestCase("***7 ")]
        [TestCase("a ***7")]
        public void A_say_notice_with_a_text_that_only_looks_like_a_mood_reports_a_local_message(string text)
        {
            Subscribe<LocalMessageReceivedEvent>();
            _connection.Connect(Host, Port, true);
            Gate.Listener.OnReceived(Opcode.SayNotice,
                Pack(packet => new SayNotice(NpcWorldId, text, null).Write(packet)));

            _connection.Drain();

            Assert.That(TakeSingle<LocalMessageReceivedEvent>().Text, Is.EqualTo(text));
        }

        [Test]
        public void A_say_writes_each_21_emoticon_as_the_99_emoticon()
        {
            _connection.Connect(Host, Port, true);

            _connection.Send(new SendLocalMessageCommand("#21 hi #21"));

            Assert.That(SayRequest.Read(new PacketReader(Gate.Sent.Single().Payload)).Text, Is.EqualTo("#99 hi #99"));
        }

        [Test]
        public void A_party_say_notice_reports_a_party_message_with_the_sender_character_id_and_the_text()
        {
            Subscribe<PartyMessageReceivedEvent>();
            _connection.Connect(Host, Port, true);
            Gate.Listener.OnReceived(Opcode.PartySayNotice,
                Unhex("00000007" + "0006" + "48656C6C6F" + "00" + "FF56BDFC"));

            _connection.Drain();

            Assert.That(TakeSingle<PartyMessageReceivedEvent>(),
                Is.EqualTo(new PartyMessageReceivedEvent(PartyMemberCharacterId, "Hello")));
        }

        [Test]
        public void A_party_say_notice_keeps_the_21_and_the_99_emoticons()
        {
            Subscribe<PartyMessageReceivedEvent>();
            _connection.Connect(Host, Port, true);
            Gate.Listener.OnReceived(Opcode.PartySayNotice,
                Unhex("00000007" + "000B" + "2332312068692023393900" + "FF56BDFC"));

            _connection.Drain();

            Assert.That(TakeSingle<PartyMessageReceivedEvent>().Text, Is.EqualTo("#21 hi #99"));
        }

        [TestCase(Opcode.GuildSayNotice, ChatChannel.Guild)]
        [TestCase(Opcode.WorldSayNotice, ChatChannel.World)]
        [TestCase(Opcode.TradeSayNotice, ChatChannel.Trade)]
        public void A_named_say_notice_reports_a_message_of_its_channel_with_the_sender_name_and_the_text(
            ushort opcode, ChatChannel channel)
        {
            Subscribe<ChatMessageReceivedEvent>();
            _connection.Connect(Host, Port, true);
            Gate.Listener.OnReceived(opcode,
                Unhex("0006" + "436F72616C" + "00" + "0006" + "48656C6C6F" + "00" + "FF56BDFC"));

            _connection.Drain();

            Assert.That(TakeSingle<ChatMessageReceivedEvent>(),
                Is.EqualTo(new ChatMessageReceivedEvent(channel, "Coral", "Hello")));
        }

        [Test]
        public void A_private_say_notice_reports_a_private_message_with_the_sender_the_target_and_the_text()
        {
            Subscribe<PrivateMessageReceivedEvent>();
            _connection.Connect(Host, Port, true);
            Gate.Listener.OnReceived(Opcode.PrivateSayNotice,
                Unhex("0006" + "436F72616C" + "00" + "0005" + "58656E61" + "00" + "0006" + "48656C6C6F" + "00"
                    + "FF56BDFC"));

            _connection.Drain();

            Assert.That(TakeSingle<PrivateMessageReceivedEvent>(),
                Is.EqualTo(new PrivateMessageReceivedEvent("Coral", "Xena", "Hello")));
        }

        [Test]
        public void A_private_message_is_sent_as_the_private_say_packet_with_the_target_name_and_the_text_as_typed()
        {
            _connection.Connect(Host, Port, true);

            _connection.Send(new SendPrivateMessageCommand("Xena", "#21 hi"));

            var sent = Gate.Sent.Single();
            Assert.That(sent.Opcode, Is.EqualTo(Opcode.PrivateSay));
            Assert.That(Convert.ToHexString(sent.Payload),
                Is.EqualTo("0005" + "58656E61" + "00" + "0007" + "233231206869" + "00"));
        }

        private static IEnumerable<TestCaseData> ChannelMessageCommands()
        {
            yield return new TestCaseData(new SendPartyMessageCommand("#21 hi"), Opcode.PartySay).SetArgDisplayNames("Party");
            yield return new TestCaseData(new SendGuildMessageCommand("#21 hi"), Opcode.GuildSay).SetArgDisplayNames("Guild");
            yield return new TestCaseData(new SendWorldMessageCommand("#21 hi"), Opcode.WorldSay).SetArgDisplayNames("World");
            yield return new TestCaseData(new SendTradeMessageCommand("#21 hi"), Opcode.TradeSay).SetArgDisplayNames("Trade");
        }

        [TestCaseSource(nameof(ChannelMessageCommands))]
        public void A_channel_say_is_sent_as_its_packet_with_the_text_as_typed(IServerCommand command, ushort opcode)
        {
            _connection.Connect(Host, Port, true);

            _connection.Send(command);

            var sent = Gate.Sent.Single();
            Assert.That(sent.Opcode, Is.EqualTo(opcode));
            Assert.That(Convert.ToHexString(sent.Payload), Is.EqualTo("0007" + "233231206869" + "00"));
        }

        [Test]
        public void An_open_npc_dialog_is_sent_as_the_request_talk_packet_for_the_talk_page()
        {
            _connection.Connect(Host, Port, true);

            _connection.Send(new OpenNpcDialogCommand(NpcWorldId));

            var sent = Gate.Sent.Single();
            Assert.That(sent.Opcode, Is.EqualTo(Opcode.RequestTalk));
            Assert.That(Convert.ToHexString(sent.Payload), Is.EqualTo("0000002A" + "012E" + "00"));
        }

        [Test]
        public void A_selected_npc_dialog_option_is_sent_as_the_request_talk_packet_for_the_function_item()
        {
            _connection.Connect(Host, Port, true);

            _connection.Send(new SelectNpcDialogOptionCommand(NpcWorldId, 3, 1));

            var sent = Gate.Sent.Single();
            Assert.That(sent.Opcode, Is.EqualTo(Opcode.RequestTalk));
            Assert.That(Convert.ToHexString(sent.Payload), Is.EqualTo("0000002A" + "012F" + "03" + "01"));
        }

        [Test]
        public void A_talk_page_reports_a_dialog_page_with_the_npc_the_command_as_the_page_and_the_text()
        {
            Subscribe<NpcDialogPageShownEvent>();
            _connection.Connect(Host, Port, true);
            Gate.Listener.OnReceived(Opcode.TalkPage,
                Pack(packet => new TalkPage(NpcWorldId, 3, "Anne: Hello").Write(packet)));

            _connection.Drain();

            var shown = TakeSingle<NpcDialogPageShownEvent>();
            Assert.That(shown.NpcId, Is.EqualTo(NpcWorldId));
            Assert.That(shown.PageId, Is.EqualTo(3));
            Assert.That(shown.Text, Is.EqualTo("Anne: Hello"));
            Assert.That(shown.Options, Is.Empty);
            Assert.That(shown.Quests, Is.Empty);
        }

        [Test]
        public void A_function_page_reports_a_dialog_page_with_the_npc_the_page_the_text_and_the_options()
        {
            Subscribe<NpcDialogPageShownEvent>();
            _connection.Connect(Host, Port, true);
            Gate.Listener.OnReceived(Opcode.FunctionPage,
                Pack(packet => new FunctionPage(NpcWorldId, 1, "Anne: Hello", ["Buy", "@Forum http://top.example"],
                    []).Write(packet)));

            _connection.Drain();

            var shown = TakeSingle<NpcDialogPageShownEvent>();
            Assert.That(shown.NpcId, Is.EqualTo(NpcWorldId));
            Assert.That(shown.PageId, Is.EqualTo(1));
            Assert.That(shown.Text, Is.EqualTo("Anne: Hello"));
            Assert.That(shown.Options, Is.EqualTo(new[] { "Buy", "@Forum http://top.example" }));
        }

        [Test]
        public void A_function_page_reports_the_quests_with_state_2_ready_1_new_4_in_progress_and_others_in_progress()
        {
            Subscribe<NpcDialogPageShownEvent>();
            _connection.Connect(Host, Port, true);
            Gate.Listener.OnReceived(Opcode.FunctionPage,
                Pack(packet => new FunctionPage(NpcWorldId, 1, "Anne: Hello", [],
                [
                    new FunctionPageQuest("Leaves", 2), new FunctionPageQuest("Herbs", 1),
                    new FunctionPageQuest("Recipe", 4), new FunctionPageQuest("Odd", 9)
                ]).Write(packet)));

            _connection.Drain();

            var quests = TakeSingle<NpcDialogPageShownEvent>().Quests;
            Assert.That(quests.Select(quest => quest.Title), Is.EqualTo(new[] { "Leaves", "Herbs", "Recipe", "Odd" }));
            Assert.That(quests.Select(quest => quest.State), Is.EqualTo(new[]
            {
                NpcDialogQuestState.Ready, NpcDialogQuestState.New, NpcDialogQuestState.InProgress,
                NpcDialogQuestState.InProgress
            }));
        }

        [Test]
        public void A_function_page_with_no_quest_count_reports_a_dialog_page()
        {
            Subscribe<NpcDialogPageShownEvent>();
            _connection.Connect(Host, Port, true);
            Gate.Listener.OnReceived(Opcode.FunctionPage,
                Unhex("0000002A" + "00" + "0006" + "416E6E653A" + "00" + "00"));

            _connection.Drain();

            Assert.That(TakeSingle<NpcDialogPageShownEvent>().Text, Is.EqualTo("Anne:"));
        }

        [Test]
        public void A_close_talk_reports_the_dialog_of_the_npc_closed()
        {
            Subscribe<NpcDialogClosedEvent>();
            _connection.Connect(Host, Port, true);
            Gate.Listener.OnReceived(Opcode.CloseTalk, Pack(packet => new CloseTalk(NpcWorldId).Write(packet)));

            _connection.Drain();

            Assert.That(TakeSingle<NpcDialogClosedEvent>().NpcId, Is.EqualTo(NpcWorldId));
        }

        [Test]
        public void A_screen_notice_reports_a_screen_notice_with_the_server_text()
        {
            Subscribe<ScreenNoticeReceivedEvent>();
            Subscribe<SystemMessageReceivedEvent>();
            _connection.Connect(Host, Port, true);
            Gate.Listener.OnReceived(Opcode.ScreenNotice,
                Pack(packet => new ScreenNotice("Quest slots are all taken.").Write(packet)));

            _connection.Drain();

            var notice = TakeSingle<ScreenNoticeReceivedEvent>();
            Assert.That(notice.Text, Is.EqualTo("Quest slots are all taken."));
        }

        [Test]
        public void A_system_info_reports_a_system_message_with_the_server_text()
        {
            Subscribe<SystemMessageReceivedEvent>();
            Subscribe<ScreenNoticeReceivedEvent>();
            _connection.Connect(Host, Port, true);
            Gate.Listener.OnReceived(Opcode.SystemInfo, Unhex("0006" + "48656C6C6F" + "00"));

            _connection.Drain();

            Assert.That(TakeSingle<SystemMessageReceivedEvent>().Text, Is.EqualTo("Hello"));
        }

        [Test]
        public void A_broadcast_reports_the_text_with_no_sender_name()
        {
            Subscribe<BroadcastReceivedEvent>();
            _connection.Connect(Host, Port, true);
            Gate.Listener.OnReceived(Opcode.Broadcast, Unhex("0003" + "474D" + "00" + "0006" + "48656C6C6F" + "00"));

            _connection.Drain();

            Assert.That(TakeSingle<BroadcastReceivedEvent>().Text, Is.EqualTo("Hello"));
        }

        [Test]
        public void A_scroll_text_reports_the_text_and_the_count_with_no_colour()
        {
            Subscribe<ScrollTextReceivedEvent>();
            _connection.Connect(Host, Port, true);
            Gate.Listener.OnReceived(Opcode.ScrollText, Unhex("0006" + "48656C6C6F" + "00" + "00000002" + "FFF6E58D"));

            _connection.Drain();

            var scrollText = TakeSingle<ScrollTextReceivedEvent>();
            Assert.That(scrollText.Text, Is.EqualTo("Hello"));
            Assert.That(scrollText.Count, Is.EqualTo(2));
        }

        [Test]
        public void A_popup_notice_reports_the_text()
        {
            Subscribe<PopupNoticeReceivedEvent>();
            _connection.Connect(Host, Port, true);
            Gate.Listener.OnReceived(Opcode.PopupNotice, Unhex("0015" + "496E76656E746F7279206973206C6F636B65642E" + "00"));

            _connection.Drain();

            Assert.That(TakeSingle<PopupNoticeReceivedEvent>().Text, Is.EqualTo("Inventory is locked."));
        }

        [Test]
        public void A_guild_info_reports_the_guild_of_the_character()
        {
            Subscribe<CharacterGuildChangedEvent>();
            _connection.Connect(Host, Port, true);
            Gate.Listener.OnReceived(Opcode.GuildInfo,
                Unhex("0000002A" + "00000005" + "0005" + "43726577" + "00" + "0005" + "59617272" + "00" + "00000002"));

            _connection.Drain();

            Assert.That(TakeSingle<CharacterGuildChangedEvent>(),
                Is.EqualTo(new CharacterGuildChangedEvent(NpcWorldId, 5, "Crew", "Yarr", 2)));
        }

        [Test]
        public void A_guild_info_after_a_guild_leave_reports_guild_id_0_and_empty_texts()
        {
            Subscribe<CharacterGuildChangedEvent>();
            _connection.Connect(Host, Port, true);
            Gate.Listener.OnReceived(Opcode.GuildInfo,
                Unhex("0000002A" + "00000000" + "0001" + "00" + "0001" + "00" + "00000000"));

            _connection.Drain();

            Assert.That(TakeSingle<CharacterGuildChangedEvent>(),
                Is.EqualTo(new CharacterGuildChangedEvent(NpcWorldId, 0, string.Empty, string.Empty, 0)));
        }

        private const string GuildT1Row = "01" + "0000000C" + "0003" + "543100" + "0001" + "00" + "0009"
                                          + "4368616D70696F6E00" + "0028" + "0001" + "00002001";

        [Test]
        public void A_pinned_guild_start_with_no_guild_reports_the_last_page_of_an_empty_list()
        {
            Subscribe<GuildMemberPageReceivedEvent>();
            _connection.Connect(Host, Port, true);
            Gate.Listener.OnReceived(Opcode.GuildMembers, Unhex("01" + "00000000" + "00"));

            _connection.Drain();

            var listed = TakeSingle<GuildMemberPageReceivedEvent>();
            Assert.That(listed.PageIndex, Is.Zero);
            Assert.That(listed.Header, Is.Null);
            Assert.That(listed.Members, Is.Empty);
            Assert.That(listed.IsLastPage, Is.True);
        }

        [Test]
        public void A_guild_start_reports_the_guild_and_each_member()
        {
            Subscribe<GuildMemberPageReceivedEvent>();
            _connection.Connect(Host, Port, true);
            Gate.Listener.OnReceived(Opcode.GuildMembers,
                Unhex("01" + "00000005" + "0005" + "43726577" + "00" + "0000000C" + GuildT1Row + "00000000" + "01"));

            _connection.Drain();

            var listed = TakeSingle<GuildMemberPageReceivedEvent>();
            Assert.That(listed.Header, Is.EqualTo(new GuildHeader(5, "Crew", 12)));
            Assert.That(listed.Members, Is.EqualTo(new[]
            {
                new GuildMember(12, "T1", "Champion", 40, true, GuildPermissions.Speak | GuildPermissions.LeaderMark)
            }));
            Assert.That(listed.IsLastPage, Is.True);
        }

        [Test]
        public void A_guild_start_of_20_rows_is_not_the_last_page()
        {
            Subscribe<GuildMemberPageReceivedEvent>();
            _connection.Connect(Host, Port, true);
            Gate.Listener.OnReceived(Opcode.GuildMembers,
                Unhex("01" + string.Concat(Enumerable.Repeat(GuildT1Row, 20)) + "00000001" + "14"));

            _connection.Drain();

            var listed = TakeSingle<GuildMemberPageReceivedEvent>();
            Assert.That(listed.PageIndex, Is.EqualTo(1));
            Assert.That(listed.Members, Has.Count.EqualTo(20));
            Assert.That(listed.IsLastPage, Is.False);
        }

        [Test]
        public void A_guild_add_reports_the_new_member()
        {
            Subscribe<GuildMemberAddedEvent>();
            _connection.Connect(Host, Port, true);
            Gate.Listener.OnReceived(Opcode.GuildMembers, Unhex("02" + GuildT1Row));

            _connection.Drain();

            Assert.That(TakeSingle<GuildMemberAddedEvent>().Member,
                Is.EqualTo(new GuildMember(12, "T1", "Champion", 40, true,
                    GuildPermissions.Speak | GuildPermissions.LeaderMark)));
        }

        [Test]
        public void A_guild_delete_reports_the_removed_member()
        {
            Subscribe<GuildMemberRemovedEvent>();
            _connection.Connect(Host, Port, true);
            Gate.Listener.OnReceived(Opcode.GuildMembers, Unhex("03" + "0000000C"));

            _connection.Drain();

            Assert.That(TakeSingle<GuildMemberRemovedEvent>(), Is.EqualTo(new GuildMemberRemovedEvent(12)));
        }

        [TestCase("04", true)]
        [TestCase("05", false)]
        public void A_guild_online_or_offline_reports_the_online_state_of_the_member(string subType, bool isOnline)
        {
            Subscribe<GuildMemberOnlineChangedEvent>();
            _connection.Connect(Host, Port, true);
            Gate.Listener.OnReceived(Opcode.GuildMembers, Unhex(subType + "0000000C"));

            _connection.Drain();

            Assert.That(TakeSingle<GuildMemberOnlineChangedEvent>(),
                Is.EqualTo(new GuildMemberOnlineChangedEvent(12, isOnline)));
        }

        [Test]
        public void A_guild_stop_reports_the_guild_stopped()
        {
            Subscribe<GuildStoppedEvent>();
            _connection.Connect(Host, Port, true);
            Gate.Listener.OnReceived(Opcode.GuildMembers, Unhex("06"));

            _connection.Drain();

            Assert.That(TakeSingle<GuildStoppedEvent>(), Is.EqualTo(new GuildStoppedEvent()));
        }

        [Test]
        public void A_guild_member_permission_reports_the_new_permission_of_the_member()
        {
            Subscribe<GuildMemberPermissionChangedEvent>();
            _connection.Connect(Host, Port, true);
            Gate.Listener.OnReceived(Opcode.GuildMemberPermission, Unhex("0000000C" + "00000021"));

            _connection.Drain();

            Assert.That(TakeSingle<GuildMemberPermissionChangedEvent>(),
                Is.EqualTo(new GuildMemberPermissionChangedEvent(12, GuildPermissions.Speak | GuildPermissions.Recruit)));
        }

        [Test]
        public void A_list_guild_applicants_is_sent_as_the_list_try_player_packet_with_no_body()
        {
            _connection.Connect(Host, Port, true);

            _connection.Send(new ListGuildApplicantsCommand());

            var sent = Gate.Sent.Single();
            Assert.That(sent.Opcode, Is.EqualTo(Opcode.GuildApplicantsRequest));
            Assert.That(sent.Payload, Is.Empty);
        }

        [Test]
        public void A_guild_applicant_list_reports_the_guild_data_and_each_applicant()
        {
            Subscribe<GuildDetailsReceivedEvent>();
            _connection.Connect(Host, Port, true);
            Gate.Listener.OnReceived(Opcode.GuildApplicants,
                Unhex("00000005" + "0005" + "43726577" + "00" + "0005" + "59617272" + "00" + "0003" + "543100"
                      + "0001" + "0050" + "0000000000000000" + "00000000" + "00000001"
                      + "00000007" + "0007" + "4F64616C797300" + "0009" + "4578706C6F72657200" + "001F"
                      + "00000001"));

            _connection.Drain();

            var listed = TakeSingle<GuildDetailsReceivedEvent>();
            Assert.That(listed.Guild, Is.EqualTo(new GuildSummary(5, "Crew", "Yarr", "T1", 80, 0, 1)));
            Assert.That(listed.Applicants, Is.EqualTo(new[] { new GuildApplicant(7, "Odalys", "Explorer", 31) }));
        }

        private const string CrewListRow = "00000005" + "0005" + "43726577" + "00" + "0005" + "59617272" + "00"
                                           + "0003" + "543100" + "0002" + "0000000000000000";

        [Test]
        public void A_guild_create_ask_reports_the_create_asked()
        {
            Subscribe<GuildNameRequestedEvent>();
            _connection.Connect(Host, Port, true);
            Gate.Listener.OnReceived(Opcode.GuildCreateAskNotice, Unhex(string.Empty));

            _connection.Drain();

            Assert.That(TakeSingle<GuildNameRequestedEvent>(), Is.EqualTo(new GuildNameRequestedEvent()));
        }

        [Test]
        public void A_created_guild_is_sent_as_the_put_name_packet_with_1_the_name_and_the_password()
        {
            _connection.Connect(Host, Port, true);

            _connection.Send(new CreateGuildCommand("Crew", "pass"));

            var sent = Gate.Sent.Single();
            Assert.That(sent.Opcode, Is.EqualTo(Opcode.GuildCreateAnswer));
            Assert.That(Convert.ToHexString(sent.Payload),
                Is.EqualTo("01" + "0005" + "43726577" + "00" + "0005" + "70617373" + "00"));
        }

        [Test]
        public void A_cancelled_guild_create_is_sent_as_the_put_name_packet_with_0_and_two_empty_strings()
        {
            _connection.Connect(Host, Port, true);

            _connection.Send(new CancelGuildCreateCommand());

            var sent = Gate.Sent.Single();
            Assert.That(sent.Opcode, Is.EqualTo(Opcode.GuildCreateAnswer));
            Assert.That(Convert.ToHexString(sent.Payload), Is.EqualTo("00" + "000100" + "000100"));
        }

        [Test]
        public void A_last_guild_list_page_reports_each_guild_and_the_last_page()
        {
            Subscribe<GuildListPageReceivedEvent>();
            _connection.Connect(Host, Port, true);
            Gate.Listener.OnReceived(Opcode.GuildList, Unhex(CrewListRow + "00000001"));

            _connection.Drain();

            var listed = TakeSingle<GuildListPageReceivedEvent>();
            Assert.That(listed.Guilds, Is.EqualTo(new[] { new GuildListRow(5, "Crew", "Yarr", "T1", 2) }));
            Assert.That(listed.IsLastPage, Is.True);
        }

        [Test]
        public void A_full_guild_list_page_is_not_the_last_page()
        {
            Subscribe<GuildListPageReceivedEvent>();
            _connection.Connect(Host, Port, true);
            Gate.Listener.OnReceived(Opcode.GuildList,
                Unhex(string.Concat(Enumerable.Repeat(CrewListRow, 20)) + "14"));

            _connection.Drain();

            var listed = TakeSingle<GuildListPageReceivedEvent>();
            Assert.That(listed.Guilds, Has.Count.EqualTo(20));
            Assert.That(listed.IsLastPage, Is.False);
        }

        [Test]
        public void A_guild_apply_is_sent_as_the_try_for_packet_with_the_guild_id()
        {
            _connection.Connect(Host, Port, true);

            _connection.Send(new ApplyToGuildCommand(5));

            var sent = Gate.Sent.Single();
            Assert.That(sent.Opcode, Is.EqualTo(Opcode.GuildApply));
            Assert.That(Convert.ToHexString(sent.Payload), Is.EqualTo("00000005"));
        }

        [Test]
        public void A_guild_apply_confirm_ask_reports_the_name_of_the_pending_guild()
        {
            Subscribe<GuildApplicationPendingEvent>();
            _connection.Connect(Host, Port, true);
            Gate.Listener.OnReceived(Opcode.GuildApplyConfirmAskNotice, Unhex("0005" + "43726577" + "00"));

            _connection.Drain();

            Assert.That(TakeSingle<GuildApplicationPendingEvent>(),
                Is.EqualTo(new GuildApplicationPendingEvent("Crew")));
        }

        [Test]
        public void A_guild_application_confirm_is_sent_as_the_apply_confirm_answer_with_1()
        {
            _connection.Connect(Host, Port, true);

            _connection.Send(new ConfirmGuildApplicationCommand());

            var sent = Gate.Sent.Single();
            Assert.That(sent.Opcode, Is.EqualTo(Opcode.GuildApplyConfirmAnswer));
            Assert.That(Convert.ToHexString(sent.Payload), Is.EqualTo("01"));
        }

        [Test]
        public void A_guild_application_cancel_is_sent_as_the_apply_confirm_answer_with_0()
        {
            _connection.Connect(Host, Port, true);

            _connection.Send(new CancelGuildApplicationCommand());

            var sent = Gate.Sent.Single();
            Assert.That(sent.Opcode, Is.EqualTo(Opcode.GuildApplyConfirmAnswer));
            Assert.That(Convert.ToHexString(sent.Payload), Is.EqualTo("00"));
        }

        [Test]
        public void A_pinned_guild_challenge_list_reports_a_leader_and_three_empty_ranks()
        {
            Subscribe<GuildWarRanksReceivedEvent>();
            _connection.Connect(Host, Port, true);
            Gate.Listener.OnReceived(Opcode.GuildChallengeList, Unhex("01000000"));

            _connection.Drain();

            var listed = TakeSingle<GuildWarRanksReceivedEvent>();
            Assert.That(listed.IsLeader, Is.True);
            Assert.That(listed.Ranks, Is.EqualTo(new[]
            {
                GuildWarRank.Empty(1), GuildWarRank.Empty(2), GuildWarRank.Empty(3)
            }));
        }

        [Test]
        public void A_guild_challenge_list_reports_a_rank_with_a_holder_and_no_challenger()
        {
            Subscribe<GuildWarRanksReceivedEvent>();
            _connection.Connect(Host, Port, true);
            Gate.Listener.OnReceived(Opcode.GuildChallengeList,
                Unhex("00" + "00" + "02" + "01" + "0005" + "43726577" + "00" + "000100" + "002DC6C0" + "00"));

            _connection.Drain();

            var listed = TakeSingle<GuildWarRanksReceivedEvent>();
            Assert.That(listed.IsLeader, Is.False);
            Assert.That(listed.Ranks[1], Is.EqualTo(new GuildWarRank(2, true, true, "Crew", string.Empty, 3_000_000)));
        }

        [Test]
        public void A_guild_challenge_list_with_no_fields_reports_three_empty_ranks_and_no_leader()
        {
            Subscribe<GuildWarRanksReceivedEvent>();
            _connection.Connect(Host, Port, true);
            Gate.Listener.OnReceived(Opcode.GuildChallengeList, Unhex(string.Empty));

            _connection.Drain();

            var listed = TakeSingle<GuildWarRanksReceivedEvent>();
            Assert.That(listed.IsLeader, Is.False);
            Assert.That(listed.Ranks.All(rank => !rank.IsHeld), Is.True);
        }

        [Test]
        public void A_guild_war_challenge_is_sent_as_the_challenge_packet_with_the_rank_and_the_bid()
        {
            _connection.Connect(Host, Port, true);

            _connection.Send(new ChallengeGuildWarRankCommand(1, 6_250_000));

            var sent = Gate.Sent.Single();
            Assert.That(sent.Opcode, Is.EqualTo(Opcode.GuildChallenge));
            Assert.That(Convert.ToHexString(sent.Payload), Is.EqualTo("01" + "005F5E10"));
        }

        [Test]
        public void A_guild_war_rank_claim_is_sent_as_the_rank_claim_packet_with_the_rank_and_the_bid()
        {
            _connection.Connect(Host, Port, true);

            _connection.Send(new ClaimGuildWarRankCommand(3, 1_000_000));

            var sent = Gate.Sent.Single();
            Assert.That(sent.Opcode, Is.EqualTo(Opcode.GuildRankClaim));
            Assert.That(Convert.ToHexString(sent.Payload), Is.EqualTo("03" + "000F4240"));
        }

        private static IEnumerable<TestCaseData> GuildManagementCommands()
        {
            yield return new TestCaseData(new ApproveGuildApplicantCommand(4), Opcode.GuildApprove, "00000004")
                .SetArgDisplayNames("Approve");
            yield return new TestCaseData(new RejectGuildApplicantCommand(4), Opcode.GuildReject, "00000004")
                .SetArgDisplayNames("Reject");
            yield return new TestCaseData(new KickGuildMemberCommand(4), Opcode.GuildKick, "00000004")
                .SetArgDisplayNames("Kick");
            yield return new TestCaseData(new LeaveGuildCommand(), Opcode.GuildLeave, string.Empty)
                .SetArgDisplayNames("Leave");
            yield return new TestCaseData(new DisbandGuildCommand("pass"), Opcode.GuildDisband,
                "0005" + "70617373" + "00").SetArgDisplayNames("Disband");
            yield return new TestCaseData(new ChangeGuildMottoCommand("Yarr"), Opcode.GuildMotto,
                "0005" + "59617272" + "00").SetArgDisplayNames("Motto");
            yield return new TestCaseData(
                new ChangeGuildPermissionCommand(4, GuildPermissions.Speak | GuildPermissions.Recruit
                    | GuildPermissions.LeaderMark), Opcode.GuildPermission, "00000004" + "00002021")
                .SetArgDisplayNames("Permission");
        }

        [TestCaseSource(nameof(GuildManagementCommands))]
        public void A_guild_management_command_is_sent_as_its_packet(IServerCommand command, ushort opcode,
            string payloadHex)
        {
            _connection.Connect(Host, Port, true);

            _connection.Send(command);

            var sent = Gate.Sent.Single();
            Assert.That(sent.Opcode, Is.EqualTo(opcode));
            Assert.That(Convert.ToHexString(sent.Payload), Is.EqualTo(payloadHex));
        }

        [TestCase(Opcode.GuildLeaveNotice)]
        [TestCase(Opcode.GuildKickNotice)]
        public void A_guild_leave_or_kick_notice_gives_no_event_and_no_fault(ushort opcode)
        {
            var observer = ConnectObserved();

            Gate.Listener.OnReceived(opcode, Unhex(string.Empty));

            var observed = observer.Packets.Single();
            Assert.That(observed.Messages, Is.Empty);
            Assert.That(observed.EmptyReason, Is.EqualTo(EmptyPacketReason.DecodedToNothing));
        }

        [Test]
        public void A_guild_notice_reports_a_system_message_with_the_server_text()
        {
            Subscribe<SystemMessageReceivedEvent>();
            _connection.Connect(Host, Port, true);
            Gate.Listener.OnReceived(Opcode.GuildNotice, Unhex("0006" + "48656C6C6F" + "00"));

            _connection.Drain();

            Assert.That(TakeSingle<SystemMessageReceivedEvent>().Text, Is.EqualTo("Hello"));
        }

        [Test]
        public void A_selected_npc_dialog_quest_is_sent_as_the_request_talk_packet_for_the_mission_select()
        {
            _connection.Connect(Host, Port, true);

            _connection.Send(new SelectNpcDialogQuestCommand(NpcWorldId, 2));

            var sent = Gate.Sent.Single();
            Assert.That(sent.Opcode, Is.EqualTo(Opcode.RequestTalk));
            Assert.That(Convert.ToHexString(sent.Payload), Is.EqualTo("0000002A" + "0142" + "04" + "02"));
        }

        [Test]
        public void An_accepted_quest_is_sent_as_the_mission_page_accept_with_no_reward_and_parameter_0()
        {
            _connection.Connect(Host, Port, true);

            _connection.Send(new AcceptQuestCommand(NpcWorldId));

            var sent = Gate.Sent.Single();
            Assert.That(sent.Opcode, Is.EqualTo(Opcode.RequestTalk));
            Assert.That(Convert.ToHexString(sent.Payload), Is.EqualTo("0000002A" + "0142" + "06" + "00" + "00"));
        }

        [Test]
        public void A_completed_quest_is_sent_as_the_mission_page_delivery_with_the_reward_and_parameter_0()
        {
            _connection.Connect(Host, Port, true);

            _connection.Send(new CompleteQuestCommand(NpcWorldId, 1));

            var sent = Gate.Sent.Single();
            Assert.That(sent.Opcode, Is.EqualTo(Opcode.RequestTalk));
            Assert.That(Convert.ToHexString(sent.Payload), Is.EqualTo("0000002A" + "0142" + "07" + "01" + "00"));
        }

        [TestCase(MissionPage.Accept, NpcDialogQuestState.New)]
        [TestCase(MissionPage.Delivery, NpcDialogQuestState.Ready)]
        [TestCase(MissionPage.Pending, NpcDialogQuestState.InProgress)]
        public void A_mission_page_reports_a_quest_page_in_the_state_of_its_command(byte command,
            NpcDialogQuestState state)
        {
            Subscribe<QuestPageShownEvent>();
            _connection.Connect(Host, Port, true);
            Gate.Listener.OnReceived(Opcode.MissionPage,
                Pack(packet => new MissionPage(command, NpcWorldId, "Herbs", HerbsContent()).Write(packet)));

            _connection.Drain();

            var page = TakeSingle<QuestPageShownEvent>();
            Assert.That(page.NpcId, Is.EqualTo(NpcWorldId));
            Assert.That(page.State, Is.EqualTo(state));
            Assert.That(page.Title, Is.EqualTo("Herbs"));
            Assert.That(page.Details.Text, Is.EqualTo("Ditto: Bring me herbs."));
        }

        [Test]
        public void A_mission_page_reports_the_objectives_with_their_kind_target_and_counts()
        {
            Subscribe<QuestPageShownEvent>();
            _connection.Connect(Host, Port, true);
            Gate.Listener.OnReceived(Opcode.MissionPage,
                Pack(packet => new MissionPage(MissionPage.Pending, NpcWorldId, "Herbs", HerbsContent()).Write(packet)));

            _connection.Drain();

            Assert.That(TakeSingle<QuestPageShownEvent>().Details.Objectives, Is.EqualTo(new[]
            {
                new QuestObjective(QuestObjectiveKind.Item, 200, 10, 3, string.Empty),
                new QuestObjective(QuestObjectiveKind.Kill, 100, 5, 2, string.Empty),
                new QuestObjective(QuestObjectiveKind.Text, 0, 0, 0, "Talk to Senna")
            }));
        }

        [Test]
        public void A_mission_page_reports_the_reward_mode_and_each_reward_with_its_value_and_count()
        {
            Subscribe<QuestPageShownEvent>();
            _connection.Connect(Host, Port, true);
            Gate.Listener.OnReceived(Opcode.MissionPage,
                Pack(packet => new MissionPage(MissionPage.Delivery, NpcWorldId, "Herbs", HerbsContent()).Write(packet)));

            _connection.Drain();

            var details = TakeSingle<QuestPageShownEvent>().Details;
            Assert.That(details.RewardMode, Is.EqualTo(QuestRewardMode.SelectOne));
            Assert.That(details.Rewards, Is.EqualTo(new[]
            {
                new QuestReward(QuestRewardKind.Item, 3856, 2), new QuestReward(QuestRewardKind.Money, 500, 0),
                new QuestReward(QuestRewardKind.Fame, 5, 0), new QuestReward(QuestRewardKind.TradeTax, 3, 1),
                new QuestReward(QuestRewardKind.FairyExperience, 40, 10), new QuestReward(QuestRewardKind.Unknown, 1, 1)
            }));
        }

        [Test]
        public void A_mission_page_with_select_type_1_or_another_value_gives_all_rewards()
        {
            Subscribe<QuestPageShownEvent>();
            _connection.Connect(Host, Port, true);
            Gate.Listener.OnReceived(Opcode.MissionPage,
                Pack(packet => new MissionPage(MissionPage.Delivery, NpcWorldId, "Herbs",
                    new MissionContent([], MissionContent.SelectAll, [], "")).Write(packet)));
            Gate.Listener.OnReceived(Opcode.MissionPage,
                Pack(packet => new MissionPage(MissionPage.Delivery, NpcWorldId, "Herbs",
                    new MissionContent([], 7, [], "")).Write(packet)));

            _connection.Drain();

            Assert.That(_delivered.Cast<QuestPageShownEvent>().Select(page => page.Details.RewardMode),
                Is.EqualTo(new[] { QuestRewardMode.All, QuestRewardMode.All }));
        }

        [Test]
        public void A_mission_page_with_an_unknown_need_kind_is_dropped()
        {
            Subscribe<QuestPageShownEvent>();
            _connection.Connect(Host, Port, true);

            Assert.That(() => Gate.Listener.OnReceived(Opcode.MissionPage,
                    Unhex("08" + "0000002A" + "0001" + "00" + "01" + "02" + "0001" + "0001" + "01")),
                Throws.InstanceOf<System.IO.InvalidDataException>());

            _connection.Drain();

            Assert.That(_delivered, Is.Empty);
        }

        [Test]
        public void A_quest_log_sync_is_sent_as_the_mission_log_request_with_no_body()
        {
            _connection.Connect(Host, Port, true);

            _connection.Send(new SyncQuestLogCommand());

            var sent = Gate.Sent.Single();
            Assert.That(sent.Opcode, Is.EqualTo(Opcode.MissionLogRequest));
            Assert.That(sent.Payload, Is.Empty);
        }

        [Test]
        public void A_quest_details_sync_and_an_abandon_are_sent_with_the_quest_id()
        {
            _connection.Connect(Host, Port, true);

            _connection.Send(new SyncQuestDetailsCommand(1234));
            _connection.Send(new AbandonQuestCommand(1234));

            Assert.That(Gate.Sent.Select(sent => sent.Opcode),
                Is.EqualTo(new[] { Opcode.MissionLogInfoRequest, Opcode.MissionLogClearRequest }));
            Assert.That(Gate.Sent.Select(sent => Convert.ToHexString(sent.Payload)), Is.EqualTo(new[] { "04D2", "04D2" }));
        }

        [Test]
        public void A_mission_log_reports_the_quest_log_with_state_0_in_progress_1_complete_2_failed()
        {
            Subscribe<QuestLogListedEvent>();
            _connection.Connect(Host, Port, true);
            Gate.Listener.OnReceived(Opcode.MissionLog, Unhex("03" + "04D2" + "00" + "0010" + "01" + "0011" + "02"));

            _connection.Drain();

            Assert.That(TakeSingle<QuestLogListedEvent>().Entries, Is.EqualTo(new[]
            {
                new QuestLogEntry(1234, QuestLogState.InProgress), new QuestLogEntry(16, QuestLogState.Complete),
                new QuestLogEntry(17, QuestLogState.Failed)
            }));
        }

        [Test]
        public void A_mission_log_info_reports_the_quest_details()
        {
            Subscribe<QuestDetailsShownEvent>();
            _connection.Connect(Host, Port, true);
            Gate.Listener.OnReceived(Opcode.MissionLogInfo,
                Pack(packet => new MissionLogInfo(1234, "Herbs", HerbsContent()).Write(packet)));

            _connection.Drain();

            var shown = TakeSingle<QuestDetailsShownEvent>();
            Assert.That(shown.QuestId, Is.EqualTo(1234));
            Assert.That(shown.Title, Is.EqualTo("Herbs"));
            Assert.That(shown.Details.Objectives, Has.Count.EqualTo(3));
            Assert.That(shown.Details.Rewards, Has.Count.EqualTo(6));
        }

        [Test]
        public void A_mission_log_change_in_both_forms_reports_the_new_state_of_the_quest()
        {
            Subscribe<QuestLogStateChangedEvent>();
            _connection.Connect(Host, Port, true);
            Gate.Listener.OnReceived(Opcode.MissionLogChange, Unhex("04D2" + "01"));
            Gate.Listener.OnReceived(Opcode.MissionLogChange, Unhex("03" + "04D2" + "02"));

            _connection.Drain();

            var changes = _delivered.Cast<QuestLogStateChangedEvent>().ToList();
            Assert.That(changes.Select(change => change.QuestId), Is.EqualTo(new[] { 1234, 1234 }));
            Assert.That(changes.Select(change => change.State),
                Is.EqualTo(new[] { QuestLogState.Complete, QuestLogState.Failed }));
        }

        [Test]
        public void A_mission_log_add_and_a_mission_log_clear_report_the_quest_added_and_removed()
        {
            Subscribe<QuestLogAddedEvent>();
            Subscribe<QuestLogRemovedEvent>();
            _connection.Connect(Host, Port, true);
            Gate.Listener.OnReceived(Opcode.MissionLogAdd, Unhex("04D2" + "00"));
            Gate.Listener.OnReceived(Opcode.MissionLogClear, Unhex("04D2"));

            _connection.Drain();

            var added = (QuestLogAddedEvent)_delivered[0];
            Assert.That(added.QuestId, Is.EqualTo(1234));
            Assert.That(added.State, Is.EqualTo(QuestLogState.InProgress));
            Assert.That(((QuestLogRemovedEvent)_delivered[1]).QuestId, Is.EqualTo(1234));
        }

        [TestCase(TriggerAction.Kill, QuestObjectiveKind.Kill)]
        [TestCase(TriggerAction.GetItem, QuestObjectiveKind.Item)]
        public void A_kill_or_get_item_trigger_action_reports_quest_progress(byte type, QuestObjectiveKind kind)
        {
            Subscribe<QuestProgressChangedEvent>();
            _connection.Connect(Host, Port, true);
            Gate.Listener.OnReceived(Opcode.TriggerAction, Pack(packet => new TriggerAction(type, 100, 5, 3).Write(packet)));

            _connection.Drain();

            var progress = TakeSingle<QuestProgressChangedEvent>();
            Assert.That(progress.Kind, Is.EqualTo(kind));
            Assert.That(progress.TargetId, Is.EqualTo(100));
            Assert.That(progress.Count, Is.EqualTo(5));
            Assert.That(progress.CurrentCount, Is.EqualTo(3));
        }

        [Test]
        public void A_pinned_quest_log_reports_its_one_quest_in_progress()
        {
            Subscribe<QuestLogListedEvent>();
            _connection.Connect(Host, Port, true);
            Gate.Listener.OnReceived(Opcode.MissionLog, Unhex(PinnedFoodForTheNavyLogHex));

            _connection.Drain();

            Assert.That(TakeSingle<QuestLogListedEvent>().Entries,
                Is.EqualTo(new[] { new QuestLogEntry(204, QuestLogState.InProgress) }));
        }

        [Test]
        public void Pinned_quest_details_report_the_name_the_item_objectives_and_the_text()
        {
            Subscribe<QuestDetailsShownEvent>();
            _connection.Connect(Host, Port, true);
            Gate.Listener.OnReceived(Opcode.MissionLogInfo, Unhex(PinnedFoodForTheNavyDetailsHex));

            _connection.Drain();

            var shown = TakeSingle<QuestDetailsShownEvent>();
            Assert.That(shown.QuestId, Is.EqualTo(204));
            Assert.That(shown.Title, Is.EqualTo("Food for the Navy"));
            Assert.That(shown.Details.Objectives, Is.EqualTo(new[]
            {
                new QuestObjective(QuestObjectiveKind.Item, 3963, 5, 0, string.Empty),
                new QuestObjective(QuestObjectiveKind.Item, 3964, 10, 0, string.Empty),
                new QuestObjective(QuestObjectiveKind.Item, 3116, 10, 5, string.Empty)
            }));
            Assert.That(shown.Details.RewardMode, Is.EqualTo(QuestRewardMode.SelectOne));
            Assert.That(shown.Details.Rewards, Is.Empty);
            Assert.That(shown.Details.Text, Does.StartWith("<t>I don't think you are capable"));
        }

        [Test]
        public void A_pinned_system_message_reports_its_text()
        {
            Subscribe<SystemMessageReceivedEvent>();
            _connection.Connect(Host, Port, true);
            Gate.Listener.OnReceived(Opcode.SystemInfo, Unhex(PinnedNoPermissionHex));

            _connection.Drain();

            Assert.That(TakeSingle<SystemMessageReceivedEvent>().Text, Is.EqualTo("No permisison\n"));
        }

        [Test]
        public void A_pinned_npc_state_change_reports_the_ready_quest_mark_of_the_npc()
        {
            Subscribe<NpcQuestMarkChangedEvent>();
            _connection.Connect(Host, Port, true);
            Gate.Listener.OnReceived(Opcode.NpcStateChange, Unhex(PinnedSennaStateChangeHex));

            _connection.Drain();

            var changed = TakeSingle<NpcQuestMarkChangedEvent>();
            Assert.That(changed.WorldId, Is.EqualTo(2_952_800_476u));
            Assert.That(changed.Mark, Is.EqualTo(NpcQuestMark.Ready));
        }

        [TestCase((byte)0, NpcQuestMark.None)]
        [TestCase((byte)1, NpcQuestMark.New)]
        [TestCase((byte)4, NpcQuestMark.InProgress)]
        [TestCase((byte)8, NpcQuestMark.None)]
        [TestCase((byte)5, NpcQuestMark.New)]
        [TestCase((byte)7, NpcQuestMark.Ready)]
        public void An_npc_state_change_reports_the_quest_mark_of_the_highest_state_bit(byte npcState,
            NpcQuestMark mark)
        {
            Subscribe<NpcQuestMarkChangedEvent>();
            _connection.Connect(Host, Port, true);
            Gate.Listener.OnReceived(Opcode.NpcStateChange,
                Pack(packet => new NpcStateChange(42, npcState).Write(packet)));

            _connection.Drain();

            Assert.That(TakeSingle<NpcQuestMarkChangedEvent>().Mark, Is.EqualTo(mark));
        }

        [Test]
        public void A_trigger_action_of_another_kind_reports_nothing()
        {
            Subscribe<QuestProgressChangedEvent>();
            _connection.Connect(Host, Port, true);
            Gate.Listener.OnReceived(Opcode.TriggerAction, Pack(packet => new TriggerAction(7, 1, 0, 0).Write(packet)));

            _connection.Drain();

            Assert.That(_delivered, Is.Empty);
        }

        [Test]
        public void A_pinned_join_reports_the_full_list_and_the_member_that_joined()
        {
            Subscribe<PartyChangedEvent>();
            _connection.Connect(Host, Port, true);
            Gate.Listener.OnReceived(Opcode.PartyRefresh, Unhex(PinnedPartyJoinHex));

            _connection.Drain();

            var changed = TakeSingle<PartyChangedEvent>();
            Assert.That(changed.Kind, Is.EqualTo(PartyChangeKind.Joined));
            Assert.That(changed.ChangedMemberName, Is.EqualTo("Observer2"));
            Assert.That(changed.Members, Is.EqualTo(new[] { new PartyMember(12, "T1"), new PartyMember(4, "Observer2") }));
        }

        [TestCase(PinnedMemberLeavesHex, PartyChangeKind.Left, "Observer2")]
        [TestCase(PinnedKickHex, PartyChangeKind.Kicked, "Observer2")]
        [TestCase(PinnedLeaderLeavesHex, PartyChangeKind.Left, "T1")]
        public void A_pinned_change_that_leaves_one_member_ends_the_party(string hex, PartyChangeKind kind,
            string changedMemberName)
        {
            Subscribe<PartyChangedEvent>();
            _connection.Connect(Host, Port, true);
            Gate.Listener.OnReceived(Opcode.PartyRefresh, Unhex(hex));

            _connection.Drain();

            var changed = TakeSingle<PartyChangedEvent>();
            Assert.That(changed.Kind, Is.EqualTo(kind));
            Assert.That(changed.ChangedMemberName, Is.EqualTo(changedMemberName));
            Assert.That(changed.Members, Is.Empty);
        }

        [TestCase(PartyRefresh.Leave, PartyChangeKind.Left)]
        [TestCase(PartyRefresh.Kick, PartyChangeKind.Kicked)]
        public void A_change_that_leaves_two_members_reports_the_list_without_its_last_entry(byte refreshKind,
            PartyChangeKind kind)
        {
            Subscribe<PartyChangedEvent>();
            _connection.Connect(Host, Port, true);
            Gate.Listener.OnReceived(Opcode.PartyRefresh, Pack(packet => new PartyRefresh(refreshKind,
            [
                new PartyMemberInfo(12, "T1", string.Empty, 1),
                new PartyMemberInfo(4, "Observer2", string.Empty, 1),
                new PartyMemberInfo(7, "Anne", string.Empty, 1),
            ]).Write(packet)));

            _connection.Drain();

            var changed = TakeSingle<PartyChangedEvent>();
            Assert.That(changed.Kind, Is.EqualTo(kind));
            Assert.That(changed.ChangedMemberName, Is.EqualTo("Anne"));
            Assert.That(changed.Members, Is.EqualTo(new[] { new PartyMember(12, "T1"), new PartyMember(4, "Observer2") }));
        }

        [TestCase(3)]
        [TestCase(4)]
        [TestCase(5)]
        public void A_refresh_of_a_kind_the_client_never_receives_reports_nothing_and_is_logged(byte refreshKind)
        {
            Subscribe<PartyChangedEvent>();
            _connection.Connect(Host, Port, true);
            Gate.Listener.OnReceived(Opcode.PartyRefresh, Pack(packet => new PartyRefresh(refreshKind,
                [new PartyMemberInfo(12, "T1", string.Empty, 1)]).Write(packet)));

            _connection.Drain();

            Assert.That(_delivered, Is.Empty);
            Assert.That(_log.Entries.Single().Level, Is.EqualTo(LogLevel.Info));
        }

        [Test]
        public void Pinned_member_vitals_report_the_vitals_the_level_and_the_look()
        {
            Subscribe<PartyMemberVitalsChangedEvent>();
            _connection.Connect(Host, Port, true);
            Gate.Listener.OnReceived(Opcode.PartyMemberVitals, Unhex(PinnedObserver2VitalsHex));

            _connection.Drain();

            var changed = TakeSingle<PartyMemberVitalsChangedEvent>();
            Assert.That(changed.MemberId, Is.EqualTo(4u));
            Assert.That(changed.Vitals.Level, Is.EqualTo(1));
            Assert.That(changed.Vitals.Hp, Is.EqualTo(109));
            Assert.That(changed.Vitals.MaxHp, Is.EqualTo(109));
            Assert.That(changed.Vitals.Sp, Is.EqualTo(28));
            Assert.That(changed.Vitals.MaxSp, Is.EqualTo(38));
            Assert.That(changed.Vitals.TypeId, Is.EqualTo(1));
            Assert.That(changed.Vitals.Look.HairId, Is.EqualTo(2000));
            Assert.That(changed.Vitals.Look.EquipmentIds[FairyLink], Is.EqualTo(FairyOfLuck));
            Assert.That(changed.Vitals.Look.Fairy.AppearanceItemId, Is.EqualTo(FairyOfLifeApparel));
        }

        [Test]
        public void A_pinned_leader_notice_reports_the_character_and_its_team_leader()
        {
            Subscribe<CharacterTeamLeaderChangedEvent>();
            _connection.Connect(Host, Port, true);
            Gate.Listener.OnReceived(Opcode.PartyLeaderNotice, Unhex(PinnedLedByT1Hex));

            _connection.Drain();

            var changed = TakeSingle<CharacterTeamLeaderChangedEvent>();
            Assert.That(changed.WorldId, Is.EqualTo(4u));
            Assert.That(changed.TeamLeaderId, Is.EqualTo(12u));
        }

        [Test]
        public void A_pinned_leader_notice_after_the_party_ended_reports_no_team_leader()
        {
            Subscribe<CharacterTeamLeaderChangedEvent>();
            _connection.Connect(Host, Port, true);
            Gate.Listener.OnReceived(Opcode.PartyLeaderNotice, Unhex(PinnedLeaderClearedHex));

            _connection.Drain();

            var changed = TakeSingle<CharacterTeamLeaderChangedEvent>();
            Assert.That(changed.WorldId, Is.EqualTo(12u));
            Assert.That(changed.TeamLeaderId, Is.Zero);
        }

        [Test]
        public void A_send_before_any_connection_is_logged_and_dropped()
        {
            _connection.Send(new LogInCommand(Account, Password));

            Assert.That(_gates, Is.Empty);
            Assert.That(_log.Entries.Select(entry => entry.Level), Is.EqualTo(new[] { LogLevel.Warning }));
        }

        [Test]
        public void A_send_after_the_disconnect_landed_is_logged_and_dropped()
        {
            _connection.Connect(Host, Port, true);
            Gate.Listener.OnClosed(CloseReason.GateClosed);
            _connection.Drain();

            _connection.Send(new LogInCommand(Account, Password));

            Assert.That(Gate.Sent, Is.Empty);
            Assert.That(_log.Entries.Select(entry => entry.Level), Is.EqualTo(new[] { LogLevel.Warning }));
        }

        [Test]
        public void A_connection_is_open_from_the_connect_until_the_disconnect_lands()
        {
            Assert.That(_connection.IsOpen, Is.False);

            _connection.Connect(Host, Port, true);

            Assert.That(_connection.IsOpen, Is.True);

            Gate.Listener.OnClosed(CloseReason.GateClosed);
            _connection.Drain();

            Assert.That(_connection.IsOpen, Is.False);
        }

        [Test]
        public void A_command_with_no_encoder_is_refused()
        {
            _connection.Connect(Host, Port, true);

            Assert.Throws<ArgumentException>(() => _connection.Send(new UnknownCommand()));
        }

        [TestCase(CloseReason.CallerClosed, DisconnectReason.ClientClosed)]
        [TestCase(CloseReason.Unreachable, DisconnectReason.Unreachable)]
        [TestCase(CloseReason.HandshakeFailed, DisconnectReason.HandshakeFailed)]
        [TestCase(CloseReason.GateClosed, DisconnectReason.ServerClosed)]
        [TestCase(CloseReason.TimedOut, DisconnectReason.TimedOut)]
        [TestCase(CloseReason.Broken, DisconnectReason.Broken)]
        public void Every_close_reason_goes_to_the_consumer(CloseReason closeReason, DisconnectReason expected)
        {
            Subscribe<DisconnectedEvent>();
            _connection.Connect(Host, Port, true);
            Gate.Listener.OnClosed(closeReason);

            _connection.Drain();

            Assert.That(TakeSingle<DisconnectedEvent>().Reason, Is.EqualTo(expected));
        }

        [Test]
        public void Closing_reports_the_disconnect_on_the_next_drain()
        {
            Subscribe<DisconnectedEvent>();
            _connection.Connect(Host, Port, true);

            _connection.Close();

            Assert.That(Gate.IsDisposed, Is.True);
            Assert.That(_delivered, Is.Empty);

            _connection.Drain();

            Assert.That(TakeSingle<DisconnectedEvent>().Reason, Is.EqualTo(DisconnectReason.ClientClosed));
        }

        [Test]
        public void A_close_from_inside_a_handler_lands_on_the_next_drain()
        {
            _connection.Subscribe<ConnectedEvent>(_ => _connection.Close());
            Subscribe<DisconnectedEvent>();
            _connection.Connect(Host, Port, true);
            Gate.Listener.OnOpened();

            _connection.Drain();

            Assert.That(_delivered, Is.Empty);

            _connection.Drain();

            Assert.That(TakeSingle<DisconnectedEvent>().Reason, Is.EqualTo(DisconnectReason.ClientClosed));
        }

        [Test]
        public void Handlers_run_on_the_draining_thread_in_the_order_the_packets_were_received()
        {
            var threads = new List<int>();
            _connection.Subscribe<LoginFailedEvent>(rejected =>
            {
                threads.Add(Environment.CurrentManagedThreadId);
                _delivered.Add(rejected);
            });
            _connection.Connect(Host, Port, true);
            var listener = Gate.Listener;

            RunOnAnotherThread(() =>
            {
                for (ushort code = 1; code <= 3; code++)
                {
                    listener.OnReceived(Opcode.LoginReply, BuildRefusedReply(code, string.Empty));
                }
            });
            _connection.Drain();

            Assert.That(threads, Is.EqualTo(Enumerable.Repeat(Environment.CurrentManagedThreadId, 3)));
            Assert.That(_delivered.Cast<LoginFailedEvent>().Select(rejected => rejected.Code), Is.EqualTo(new[]
            {
                ServerErrorCode.GateLineError, ServerErrorCode.NotSelectingCharacter, ServerErrorCode.NotPlaying
            }));
        }

        [Test]
        public void Messages_that_arrive_while_the_drain_is_held_are_delivered_in_order_once_it_resumes()
        {
            Subscribe<LoginFailedEvent>();
            _connection.Connect(Host, Port, true);
            _connection.PauseDrain();

            for (ushort code = 1; code <= 3; code++)
            {
                Gate.Listener.OnReceived(Opcode.LoginReply, BuildRefusedReply(code, string.Empty));
                _connection.Drain();
            }

            Assert.That(_delivered, Is.Empty);

            _connection.ResumeDrain();
            _connection.Drain();

            Assert.That(_delivered.Cast<LoginFailedEvent>().Select(failed => failed.Code), Is.EqualTo(new[]
            {
                ServerErrorCode.GateLineError, ServerErrorCode.NotSelectingCharacter, ServerErrorCode.NotPlaying
            }));
        }

        [Test]
        public void A_handler_that_holds_the_drain_leaves_what_follows_until_it_resumes()
        {
            _connection.Subscribe<MapEnteredEvent>(_ => _connection.PauseDrain());
            Subscribe<DisconnectedEvent>();
            _connection.Connect(Host, Port, true);
            Gate.Listener.OnReceived(Opcode.EnterMap, Pack(packet => BuildEnterMapReply().Write(packet)));
            Gate.Listener.OnClosed(CloseReason.GateClosed);

            _connection.Drain();

            Assert.That(_delivered, Is.Empty);

            _connection.ResumeDrain();
            _connection.Drain();

            Assert.That(TakeSingle<DisconnectedEvent>().Reason, Is.EqualTo(DisconnectReason.ServerClosed));
        }

        [Test]
        public void Connecting_again_closes_the_earlier_connection()
        {
            _connection.Connect(Host, Port, true);
            var earlier = Gate;

            _connection.Connect(Host, Port, true);

            Assert.That(earlier.IsDisposed, Is.True);
            Assert.That(Gate, Is.Not.SameAs(earlier));
            Assert.That(Gate.IsDisposed, Is.False);
        }

        [Test]
        public void The_close_of_a_replaced_connection_is_never_delivered()
        {
            Subscribe<DisconnectedEvent>();
            _connection.Connect(Host, Port, true);

            _connection.Connect(Host, Port, true);
            _connection.Drain();

            Assert.That(_delivered, Is.Empty);
        }

        [Test]
        public void A_late_packet_from_a_replaced_connection_is_never_delivered()
        {
            Subscribe<ConnectedEvent>();
            Subscribe<LoginSucceededEvent>();
            Subscribe<DisconnectedEvent>();
            _connection.Connect(Host, Port, true);
            var replaced = Gate;
            replaced.ReportsCloseOnDispose = false;
            _connection.Connect(Host, Port, true);

            replaced.Listener.OnOpened();
            replaced.Listener.OnReceived(Opcode.LoginReply, BuildAcceptedReply("Blackbeard"));
            replaced.Listener.OnClosed(CloseReason.Broken);
            _connection.Drain();

            Assert.That(_delivered, Is.Empty);
        }

        [Test]
        public void Nothing_is_delivered_from_a_connection_after_its_disconnect()
        {
            Subscribe<ConnectedEvent>();
            Subscribe<LoginSucceededEvent>();
            Subscribe<DisconnectedEvent>();
            _connection.Connect(Host, Port, true);
            var listener = Gate.Listener;

            listener.OnClosed(CloseReason.Broken);
            listener.OnReceived(Opcode.LoginReply, BuildAcceptedReply("Blackbeard"));
            listener.OnOpened();
            listener.OnClosed(CloseReason.GateClosed);
            _connection.Drain();

            Assert.That(_delivered, Has.Count.EqualTo(1).And.All.InstanceOf<DisconnectedEvent>());
        }

        [Test]
        public void Subscriptions_survive_a_reconnect()
        {
            Subscribe<ConnectedEvent>();
            _connection.Connect(Host, Port, true);
            _connection.Connect(Host, Port, true);
            Gate.Listener.OnOpened();

            _connection.Drain();

            Assert.That(_delivered, Has.Count.EqualTo(1).And.All.InstanceOf<ConnectedEvent>());
        }

        [Test]
        public void A_handler_that_fails_is_logged_and_the_others_still_run()
        {
            _connection.Subscribe<ConnectedEvent>(_ => throw new InvalidOperationException("the handler failed"));
            Subscribe<ConnectedEvent>();
            _connection.Connect(Host, Port, true);
            Gate.Listener.OnOpened();

            _connection.Drain();

            Assert.That(_delivered, Has.Count.EqualTo(1));
            Assert.That(_log.Entries.Single().Level, Is.EqualTo(LogLevel.Error));
            Assert.That(_log.Entries.Single().Exception.Message, Is.EqualTo("the handler failed"));
        }

        [Test]
        public void A_packet_with_no_decoder_is_logged_each_time_it_is_received()
        {
            _connection.Connect(Host, Port, true);

            Gate.Listener.OnReceived(UnreadMissionList, new PacketReader(Array.Empty<byte>()));
            Gate.Listener.OnReceived(UnreadMissionList, new PacketReader(Array.Empty<byte>()));

            Assert.That(_log.Entries.Select(entry => entry.Level), Is.EqualTo(new[] { LogLevel.Info, LogLevel.Info }));
            Assert.That(_log.Entries.Select(entry => entry.Message), Has.All.Contains(UnreadMissionList.ToString()));
        }

        [Test]
        public void Subscribing_to_the_event_marker_is_refused()
        {
            Assert.Throws<ArgumentException>(() => _connection.Subscribe<IServerEvent>(_ => { }));
        }

        [Test]
        public void Subscribing_to_an_abstract_event_is_refused()
        {
            Assert.Throws<ArgumentException>(() => _connection.Subscribe<AbstractEvent>(_ => { }));
        }

        [Test]
        public void A_subscription_matches_its_exact_type_only()
        {
            Subscribe<LoginFailedEvent>();
            _connection.Connect(Host, Port, true);
            Gate.Listener.OnOpened();
            Gate.Listener.OnReceived(Opcode.LoginReply, BuildAcceptedReply("Blackbeard"));

            _connection.Drain();

            Assert.That(_delivered, Is.Empty);
        }

        [Test]
        public void A_disposed_subscription_receives_nothing_more()
        {
            var subscription = Subscribe<ConnectedEvent>();
            _connection.Connect(Host, Port, true);
            Gate.Listener.OnOpened();

            subscription.Dispose();
            _connection.Drain();

            Assert.That(_delivered, Is.Empty);
        }

        [Test]
        public void A_received_packet_with_a_decoder_is_observed_with_its_message()
        {
            var observer = ConnectObserved();

            Gate.Listener.OnReceived(Opcode.DeleteCharacterReply, Unhex("0000"));

            var observed = observer.Packets.Single();
            Assert.That(observed.Direction, Is.EqualTo(PacketDirection.Incoming));
            Assert.That(observed.Opcode, Is.EqualTo(Opcode.DeleteCharacterReply));
            Assert.That(observed.Bytes.ToArray(), Is.EqualTo(new byte[] { 0x00, 0x00 }));
            Assert.That(observed.Messages, Has.Count.EqualTo(1).And.All.InstanceOf<CharacterDeletedEvent>());
            Assert.That(observed.EmptyReason, Is.Null);
        }

        [Test]
        public void A_received_packet_with_no_decoder_is_observed_with_no_messages_and_the_reason()
        {
            var observer = ConnectObserved();

            Gate.Listener.OnReceived(UnreadMissionList, Unhex("0102"));

            var observed = observer.Packets.Single();
            Assert.That(observed.Direction, Is.EqualTo(PacketDirection.Incoming));
            Assert.That(observed.Opcode, Is.EqualTo(UnreadMissionList));
            Assert.That(observed.Bytes.ToArray(), Is.EqualTo(new byte[] { 0x01, 0x02 }));
            Assert.That(observed.Messages, Is.Empty);
            Assert.That(observed.EmptyReason, Is.EqualTo(EmptyPacketReason.NoDecoder));
        }

        [Test]
        public void A_received_packet_that_decodes_to_nothing_is_observed_with_no_messages_and_the_reason()
        {
            var observer = ConnectObserved();
            var moveWithNoPoints =
                Pack(packet => new MoveNotice(CrabWorldId, 42, new MoveInfo(0, null, [])).Write(packet));
            var bytes = moveWithNoPoints.Bytes.ToArray();

            Gate.Listener.OnReceived(Opcode.NotiAction, moveWithNoPoints);

            var observed = observer.Packets.Single();
            Assert.That(observed.Direction, Is.EqualTo(PacketDirection.Incoming));
            Assert.That(observed.Opcode, Is.EqualTo(Opcode.NotiAction));
            Assert.That(observed.Bytes.ToArray(), Is.EqualTo(bytes));
            Assert.That(observed.Messages, Is.Empty);
            Assert.That(observed.EmptyReason, Is.EqualTo(EmptyPacketReason.DecodedToNothing));
        }

        [Test]
        public void A_sent_command_is_observed_with_the_bytes_the_gate_received()
        {
            var observer = ConnectObserved();
            var command = new DeleteCharacterCommand(1, "123456");

            _connection.Send(command);

            var observed = observer.Packets.Single();
            Assert.That(observed.Direction, Is.EqualTo(PacketDirection.Outgoing));
            Assert.That(observed.Opcode, Is.EqualTo(Opcode.DeleteCharacter));
            Assert.That(observed.Messages, Is.EqualTo(new object[] { command }));
            Assert.That(observed.EmptyReason, Is.Null);
            Assert.That(observed.Bytes.ToArray(), Is.EqualTo(Gate.Sent.Single().Payload));
        }

        [Test]
        public void A_connection_with_no_observer_still_delivers_and_sends()
        {
            Subscribe<CharacterDeletedEvent>();
            _connection.Connect(Host, Port, true);

            Gate.Listener.OnReceived(Opcode.DeleteCharacterReply, Unhex("0000"));
            _connection.Send(new EndPlayCommand());
            _connection.Drain();

            Assert.That(_delivered, Has.Count.EqualTo(1).And.All.InstanceOf<CharacterDeletedEvent>());
            Assert.That(Gate.Sent.Single().Opcode, Is.EqualTo(Opcode.EndPlay));
        }

        private FakeGate Gate => _gates[^1];

        private IGateConnection OpenGate(string host, int port, bool isEncrypted)
        {
            var gate = new FakeGate(host, port, isEncrypted);
            _gates.Add(gate);

            return gate;
        }

        private RecordingPacketObserver ConnectObserved()
        {
            var observer = new RecordingPacketObserver();
            _connection = new ServerConnection(_settings, OpenGate, observer);
            _connection.Connect(Host, Port, true);

            return observer;
        }

        private IDisposable Subscribe<TEvent>() where TEvent : IServerEvent
        {
            return _connection.Subscribe<TEvent>(serverEvent => _delivered.Add(serverEvent));
        }

        private TEvent TakeSingle<TEvent>() where TEvent : IServerEvent
        {
            Assert.That(_delivered, Has.Count.EqualTo(1).And.All.InstanceOf<TEvent>());

            return (TEvent)_delivered[0];
        }

        private static PacketReader BuildAcceptedReply(params string[] names)
        {
            var characters = names
                .Select(name => new CharacterSummary(name, "Explorer", 1, 1,
                    new ushort[CharacterSummary.EquipmentSlots]))
                .ToList();

            return Pack(LoginReply.Accepted(3, characters, false));
        }

        private static MoveCommand BuildMoveCommand()
        {
            return new MoveCommand(1, [new Vector2(2246.75f, 2826.75f), new Vector2(2244.75f, 2826.75f)]);
        }

        private static uint ReadPacketId((ushort Opcode, byte[] Payload) sent)
        {
            return BeginActionRequest.Read(new PacketReader(sent.Payload)).PacketId;
        }

        private static (int, int?, int?) SummarizeSlot(BagSlot slot)
        {
            return (slot.Index, slot.Item?.ItemId, slot.Item?.Count);
        }

        private void ReceiveMove(MoveInfo move)
        {
            Gate.Listener.OnReceived(Opcode.NotiAction,
                Pack(packet => new MoveNotice(CrabWorldId, 42, move).Write(packet)));
        }

        private void ReceiveLook(LookInfo look)
        {
            Gate.Listener.OnReceived(Opcode.NotiAction,
                Pack(packet => new LookNotice(CrabWorldId, 42, look).Write(packet)));
        }

        private void ReceiveBank(KitbagSync kitbag)
        {
            Gate.Listener.OnReceived(Opcode.NotiAction,
                Pack(packet => new BankNotice(CrabWorldId, 42, kitbag).Write(packet)));
        }

        private void ReceiveGuildBank(KitbagSync kitbag)
        {
            Gate.Listener.OnReceived(Opcode.NotiAction,
                Pack(packet => new GuildBankNotice(CrabWorldId, 42, kitbag).Write(packet)));
        }

        private void ReceiveKitbag(KitbagSync kitbag)
        {
            Gate.Listener.OnReceived(Opcode.NotiAction,
                Pack(packet => new KitbagNotice(CrabWorldId, 42, kitbag).Write(packet)));
        }

        private void ReceiveFailedAction(byte reason)
        {
            Gate.Listener.OnReceived(Opcode.FailedAction,
                Pack(packet => new FailedActionNotice(1, MoveRequest.Action, reason).Write(packet)));
        }

        private void ReceiveSkillTarget(int fightState, Point? knockBackPosition, FightResult source = null,
            SkillStateSync targetStates = null)
        {
            var target = new FightResult((short)fightState, 3, [new CharacterAttribute(CharacterAttribute.Hp, 32)],
                targetStates);
            var fire = new SkillFire(1, PinnedWorldId, new Point(220349, 277825), 25,
                new Point(unchecked((int)CrabWorldId), 0), 0);

            Gate.Listener.OnReceived(Opcode.NotiAction,
                Pack(packet => new SkillTargetNotice(CrabWorldId, 42, fire, target, isCritical: true, isMissed: false,
                    knockBackPosition, source).Write(packet)));
        }

        private void ReceiveSkillSource(int fightState, byte targetType)
        {
            Gate.Listener.OnReceived(Opcode.NotiAction,
                Pack(packet => new SkillSourceNotice(PinnedWorldId, 42, 7, 90, (short)fightState, 1, 28, 1200,
                    targetType, targetType == SkillSourceNotice.EntityTarget ? CrabWorldId : 0,
                    new Point(219220, 276700), 0, [new CharacterAttribute(CharacterAttribute.Sp, 80)],
                    [new SkillStateLevel(10, 2)]).Write(packet)));
        }

        private void ReceiveStateSync(uint serverTime, params SkillState[] states)
        {
            Gate.Listener.OnReceived(Opcode.SkillStateSync,
                Pack(packet => new SkillStateNotice(CrabWorldId, serverTime, states).Write(packet)));
        }

        private void ReceiveAttributeSync(byte syncType, params CharacterAttribute[] attributes)
        {
            Gate.Listener.OnReceived(Opcode.AttributeSync,
                Pack(packet => new AttributeSync(CrabWorldId, syncType, attributes).Write(packet)));
        }

        private void ReceiveCreateSecondPasswordReply(ushort code)
        {
            Gate.Listener.OnReceived(Opcode.CreateSecondPasswordReply,
                Pack(packet => new CreateSecondPasswordReply(code).Write(packet)));
        }

        private void ReceiveChangeSecondPasswordReply(ushort code)
        {
            Gate.Listener.OnReceived(Opcode.ChangeSecondPasswordReply,
                Pack(packet => new ChangeSecondPasswordReply(code).Write(packet)));
        }

        private void ReceiveDeleteCharacterReply(ushort code)
        {
            Gate.Listener.OnReceived(Opcode.DeleteCharacterReply,
                Pack(packet => new DeleteCharacterReply(code).Write(packet)));
        }

        private static ushort[] BuildEquipmentIds()
        {
            var equipmentIds = new ushort[CharacterSummary.EquipmentSlots];

            equipmentIds[0] = (ushort)ShortHair;
            equipmentIds[RightHandLink] = (ushort)ShortSword;

            return equipmentIds;
        }

        private static PacketReader BuildRefusedReply(ushort code, string text)
        {
            return Pack(LoginReply.Refused(code, text));
        }

        private static PacketReader Pack(LoginReply reply)
        {
            return Pack(reply.Write);
        }

        private static MissionContent HerbsContent()
        {
            return new MissionContent(
                [
                    MissionNeed.Counted(MissionNeed.Item, 200, 10, 3), MissionNeed.Counted(MissionNeed.Kill, 100, 5, 2),
                    MissionNeed.Described("Talk to Senna")
                ],
                MissionContent.SelectOne,
                [
                    new MissionPrize(MissionPrize.Item, 3856, 2), new MissionPrize(MissionPrize.Money, 500, 0),
                    new MissionPrize(MissionPrize.Fame, 5, 0), new MissionPrize(MissionPrize.TradeTax, 3, 1),
                    new MissionPrize(MissionPrize.FairyExperience, 40, 10), new MissionPrize(9, 1, 1)
                ],
                "Ditto: Bring me herbs.");
        }

        private static PacketReader Unhex(string hex)
        {
            return new PacketReader(Convert.FromHexString(hex));
        }

        private static PacketReader Pack(Action<PacketWriter> write)
        {
            var packet = new PacketWriter();
            write(packet);

            return new PacketReader(packet.ToArray());
        }

        private static ItemGrid[] BuildLinks()
        {
            return Enumerable.Repeat(ItemGrid.Empty, LookInfo.LinkCount).ToArray();
        }

        private static ItemGrid BuildWornGrid(short id)
        {
            return new ItemGrid(id, 0xBEEF, 0, 1, new short[2], new short[2], 0, true, true, 0, null, 0, 0, null);
        }

        private static ItemGrid BuildFairyGrid(short id, short endure, short maxEndure, short energy, short maxEnergy,
            bool isValid = true)
        {
            var attributes = new[]
            {
                new ItemInstanceAttribute(26, 3),
                new ItemInstanceAttribute(27, 2),
                new ItemInstanceAttribute(28, 4),
                new ItemInstanceAttribute(1, 99),
                new ItemInstanceAttribute(30, 4)
            };

            return new ItemGrid(id, 0xFA1, 0, 1, new[] { endure, maxEndure }, new[] { energy, maxEnergy }, 0, isValid,
                true, 0, null, 0, 7, attributes);
        }

        private static ItemGrid BuildSwordGrid(ItemInstanceAttribute[] attributes = null, uint lockValue = 0xBEE)
        {
            return new ItemGrid(Sword, lockValue, 10, 1, new short[] { 9_000, 10_000 }, new short[] { 120, 3_450 }, 2,
                true, false, 1_800_000_000, null, 123_456, 7, attributes);
        }

        private static EnterMapReply BuildEnterMapReply(byte enterType = EnteredByCarry, LookInfo look = null,
            KitbagSlot[] kitbag = null, bool isKitbagLocked = false, string mapName = "garner", Boat[] ships = null,
            uint mainCharacterId = 1, SkillSlot[] skillBag = null, ShortcutSlot[] shortcuts = null,
            uint serverTime = 0, SkillState[] skillStates = null, bool canTeam = true)
        {
            var actor = new ActorCreate(4, 1, 1, "Blackbeard", 0, 33566253, 1, "Blackbeard", string.Empty, 1, 12,
                "Crew", "Yarr", 2, string.Empty, 1, new Point(190261, 284880), 40, 359, 9, true, 0,
                new EntityEvent(1, 1, 0, string.Empty), look ?? LookInfo.OfCharacter(0, 1, 2000, BuildLinks()), 0,
                Enumerable.Repeat(new AppendLook(0, false), AppendLook.Slots).ToArray());
            var attributes = new[]
            {
                new CharacterAttribute(CharacterAttribute.Level, 15),
                new CharacterAttribute(CharacterAttribute.Hp, 120),
                new CharacterAttribute(CharacterAttribute.MaxHp, 300),
                new CharacterAttribute(CharacterAttribute.AttackSpeed, 1800),
                new CharacterAttribute(CharacterAttribute.MoveSpeed, 480)
            };
            shortcuts ??= Enumerable.Repeat(new ShortcutSlot(0, 0), ShortcutSlot.Count).ToArray();

            return new EnterMapReply(SwitchMap.Entered(enterType, false, mapName, canTeam), false, isKitbagLocked, 0,
                actor, 28, 0, skillBag ?? Array.Empty<SkillSlot>(), serverTime, skillStates ?? [], 0, attributes,
                new KitbagSync(KitbagInit, 24, kitbag ?? Array.Empty<KitbagSlot>()), shortcuts, ships ?? Array.Empty<Boat>(),
                mainCharacterId);
        }

        private static Boat BuildShip(uint worldId = ShipWorldId, uint serverTime = 0, SkillState[] skillStates = null)
        {
            var actor = new ActorCreate(302, worldId, 1, "Blackbeard", 0, 33566300, 1, "Swordfish", string.Empty,
                0, 0, string.Empty, string.Empty, 0, string.Empty, 1, new Point(226000, 282900), 400, 180, 0, true, 0,
                new EntityEvent(1, 1, 0, string.Empty),
                LookInfo.OfBoat(0, 302, new BoatLook(0, 1, 2, 0, 3, 0, 0)), 0,
                Enumerable.Repeat(new AppendLook(0, false), AppendLook.Slots).ToArray());
            var attributes = new[]
            {
                new CharacterAttribute(CharacterAttribute.Hp, 900),
                new CharacterAttribute(CharacterAttribute.MaxHp, 1000)
            };

            return new Boat(actor, 0, attributes, new KitbagSync(KitbagInit, 0, Array.Empty<KitbagSlot>()),
                serverTime, skillStates ?? []);
        }

        private static CharacterBeginSee BuildCrabBeginSee(LookInfo look = null,
            CharacterAttribute[] attributes = null, EntityEvent entityEvent = null, byte npcType = 0, byte side = 0,
            Face seat = null, LeanInfo lean = null, uint serverTime = 0, SkillState[] skillStates = null,
            byte npcState = 0, byte gmLevel = 0, byte pkControl = 0, string stallName = "")
        {
            var noLinks = Enumerable.Repeat(ItemGrid.Empty, LookInfo.LinkCount).ToArray();
            var actor = new ActorCreate(107, CrabWorldId, CrabWorldId, string.Empty, gmLevel, 67108867, 5, "Crab",
                string.Empty, 0, 0, string.Empty, string.Empty, 0, stallName, 1, new Point(219220, 276700), 40, 90,
                0, false, side, entityEvent ?? new EntityEvent(0, 1, 0, string.Empty),
                look ?? LookInfo.OfCharacter(0, 107, 0, noLinks), pkControl,
                Enumerable.Repeat(new AppendLook(0, false), AppendLook.Slots).ToArray());
            attributes ??= new[]
            {
                new CharacterAttribute(CharacterAttribute.Level, 3),
                new CharacterAttribute(CharacterAttribute.Hp, 40),
                new CharacterAttribute(CharacterAttribute.MaxHp, 65),
                new CharacterAttribute(CharacterAttribute.MoveSpeed, 350)
            };

            var poseState = seat != null ? CharacterBeginSee.PoseSeat
                : lean != null ? CharacterBeginSee.PoseLean
                : (short)0;

            return new CharacterBeginSee(SeenNew, actor, new NpcShow(npcType, npcState), poseState, lean, seat, 0,
                attributes, serverTime, skillStates ?? []);
        }

        private static IEnumerable<TestCaseData> CastAreaCases()
        {
            yield return new TestCaseData(new short[] { 0 }, CastArea.None).SetName("{m}(none)");
            yield return new TestCaseData(new short[] { 1, 800, 150, 0 },
                new CastArea(AreaShape.Line) { Length = 8f, Width = 1.5f }).SetName("{m}(line)");
            yield return new TestCaseData(new short[] { 2, 600, 120, 0 },
                new CastArea(AreaShape.Fan) { Radius = 6f, Angle = 120f }).SetName("{m}(fan)");
            yield return new TestCaseData(new short[] { 3, 250, 0, 0 },
                new CastArea(AreaShape.Square) { HalfSide = 2.5f }).SetName("{m}(square)");
            yield return new TestCaseData(new short[] { 4, 450, 0, 0 },
                new CastArea(AreaShape.Circle) { Radius = 4.5f }).SetName("{m}(circle)");
        }

        private static void RunOnAnotherThread(Action action)
        {
            var thread = new Thread(() => action());
            thread.Start();
            thread.Join();
        }

        private class UnknownCommand : IServerCommand
        {
        }

        private abstract class AbstractEvent : IServerEvent
        {
        }

        private class RecordingPacketObserver : IPacketObserver
        {
            public List<ObservedPacket> Packets { get; } = [];

            public void Observe(ObservedPacket packet)
            {
                Packets.Add(packet);
            }
        }
    }
}
