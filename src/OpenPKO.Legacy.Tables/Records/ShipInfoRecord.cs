namespace OpenPKO.Legacy.Tables.Records
{
    public class ShipInfoRecord : TableRecord
    {
        public int DeedItemId;
        public int CharacterId;
        public int PoseId;
        public int HullId;
        public int[] EngineOptions;
        public int[] HeadOptions;
        public int[] CannonOptions;
        public int[] EquipmentOptions;
        public int LevelLimit;
        public int[] ProfessionLimits;
        public int Endurance;
        public int EnduranceRecovery;
        public int Defence;
        public int Resist;
        public int MinAttack;
        public int MaxAttack;
        public int AttackDistance;
        public int ReloadTime;
        public int SplashScope;
        public int Capacity;
        public int Supply;
        public int SupplyConsume;
        public int CannonSpeed;
        public int MoveSpeed;
        public string Description;
        public int Param;
    }
}
