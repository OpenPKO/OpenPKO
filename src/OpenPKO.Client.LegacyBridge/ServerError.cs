using OpenPKO.Client.Messages;
using OpenPKO.Logging;

namespace OpenPKO.Client.LegacyBridge
{
    public static class ServerError
    {
        private const int GateLineError = 1;
        private const int NotSelectingCharacter = 2;
        private const int NotPlaying = 3;
        private const int MapNotReached = 4;
        private const int ServerFull = 5;
        private const int VersionMismatch = 7;
        private const int EnterFailed = 8;
        private const int EnterPositionIllegal = 9;

        private const int InvalidData = 520;
        private const int GroupServerLinkError = 521;
        private const int AccountServerFailure = 522;
        private const int InvalidCharacter = 524;
        private const int TooManyCharacters = 525;
        private const int CharacterNameTaken = 526;
        private const int InvalidBirthplace = 527;
        private const int CharacterNameTooLong = 528;
        private const int InvalidCharacterName = 531;
        private const int GuildLeader = 530;
        private const int ServerBusy = 532;
        private const int WrongSecurityCode = 534;
        private const int CharacterOnline = 538;
        private const int BadBoy = 550;

        private const int InvalidAccount = 1001;
        private const int WrongPassword = 1002;
        private const int ActivationFailed = 1003;
        private const int AccountLogged = 1004;
        private const int LogoutSaving = 1005;
        private const int BannedAccount = 1006;
        private const int GroupServerLogged = 1011;
        private const int GroupServerAuthenticationFailed = 1012;
        private const int AccountOnline = 1104;
        private const int CharacterSaving = 1105;
        private const int LoggedTwice = 1106;
        private const int GroupServerDisconnected = 1107;
        private const int UnknownCommand = 1108;
        private const int LocalStoreError = 1109;
        private const int ExpiredAccount = 1110;

        public static ServerErrorCode ToCode(int code)
        {
            var errorCode = code switch
            {
                GateLineError => ServerErrorCode.GateLineError,
                NotSelectingCharacter => ServerErrorCode.NotSelectingCharacter,
                NotPlaying => ServerErrorCode.NotPlaying,
                MapNotReached => ServerErrorCode.MapNotReached,
                ServerFull => ServerErrorCode.ServerFull,
                VersionMismatch => ServerErrorCode.VersionMismatch,
                EnterFailed => ServerErrorCode.EnterFailed,
                EnterPositionIllegal => ServerErrorCode.EnterPositionIllegal,
                InvalidData => ServerErrorCode.InvalidData,
                GroupServerLinkError => ServerErrorCode.GroupServerLinkError,
                AccountServerFailure => ServerErrorCode.AccountServerFailure,
                InvalidCharacter => ServerErrorCode.InvalidCharacter,
                TooManyCharacters => ServerErrorCode.TooManyCharacters,
                CharacterNameTaken => ServerErrorCode.CharacterNameTaken,
                InvalidBirthplace => ServerErrorCode.InvalidBirthplace,
                CharacterNameTooLong => ServerErrorCode.CharacterNameTooLong,
                InvalidCharacterName => ServerErrorCode.InvalidCharacterName,
                GuildLeader => ServerErrorCode.GuildLeader,
                ServerBusy => ServerErrorCode.ServerBusy,
                WrongSecurityCode => ServerErrorCode.WrongSecurityCode,
                CharacterOnline => ServerErrorCode.CharacterOnline,
                BadBoy => ServerErrorCode.BadBoy,
                InvalidAccount => ServerErrorCode.InvalidAccount,
                WrongPassword => ServerErrorCode.WrongPassword,
                ActivationFailed => ServerErrorCode.ActivationFailed,
                AccountLogged => ServerErrorCode.AccountLogged,
                LogoutSaving => ServerErrorCode.LogoutSaving,
                BannedAccount => ServerErrorCode.BannedAccount,
                GroupServerLogged => ServerErrorCode.GroupServerLogged,
                GroupServerAuthenticationFailed => ServerErrorCode.GroupServerAuthenticationFailed,
                AccountOnline => ServerErrorCode.AccountOnline,
                CharacterSaving => ServerErrorCode.CharacterSaving,
                LoggedTwice => ServerErrorCode.LoggedTwice,
                GroupServerDisconnected => ServerErrorCode.GroupServerDisconnected,
                UnknownCommand => ServerErrorCode.UnknownCommand,
                LocalStoreError => ServerErrorCode.LocalStoreError,
                ExpiredAccount => ServerErrorCode.ExpiredAccount,
                _ => ServerErrorCode.Unknown
            };

            if (errorCode == ServerErrorCode.Unknown)
            {
                Log.Warning($"the server error code {code} is unknown");
            }

            return errorCode;
        }
    }
}
