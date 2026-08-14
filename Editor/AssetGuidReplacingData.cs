namespace KinDzaDza.GuidsReplacing
{
    public class AssetGuidReplacingData
    {
        public string AssetPath { get; private set; }
        public string CurrentGuid { get; private set; }
        public string TargetGuid { get; private set; }

        public AssetGuidReplacingData(string assetPath, string currentGUID, string targetGUID)
        {
            AssetPath = assetPath;
            CurrentGuid = currentGUID;
            TargetGuid = targetGUID;
        }
    }
}