namespace ColorGateBlast
{
    /// <summary>
    /// Boosters bought in the shop: the hint, pliers, +1 slot and revive buttons use one the player owns before
    /// asking for a rewarded ad. Their badges show how many are left instead of "AD".
    /// </summary>
    public sealed partial class LevelProgressor
    {
        private bool pliersFromBooster;

        /// <summary>Spends one owned booster (true) or does nothing (false: watch an ad instead).</summary>
        private bool UseOwned(string id, string name)
        {
            if (!SaveGame.Spend(id, 1)) return false;
            int left = SaveGame.Count(id);
            ui.ShowToast(name + " used! (" + left + " left)");
            RefreshBoosters();
            return true;
        }

        private void RefreshBoosters()
        {
            ui.SetBoosters(SaveGame.Count(Shop.BoosterHint), SaveGame.Count(Shop.BoosterPliers), SaveGame.Count(Shop.BoosterSlot), SaveGame.Count(Shop.BoosterRevive));
        }

        /// <summary>QA hook: open the shop.</summary>
        public void QaShop(string unused) { if (ui != null && ui.Shop != null) ui.Shop.Show(); }

        /// <summary>QA hook: open the Rebuild screen at a town ("" = the latest reached).</summary>
        public void QaTown(string w) { int n; if (ui != null && ui.Town != null) ui.Town.Show(int.TryParse(w, out n) ? n : 0); }

        /// <summary>QA hook: "buy,id" / "gift" / "ad" in the shop; "build,town" builds the next landmark there.</summary>
        public void QaStore(string arg)
        {
            string[] a = (arg ?? "").Split(',');
            if (a[0] == "buy" && a.Length > 1) ui.Shop.QaBuy(a[1]);
            else if (a[0] == "gift") ui.Shop.QaGift();
            else if (a[0] == "ad") ui.Shop.QaAd();
            else if (a[0] == "build" && a.Length > 1) { int w; if (int.TryParse(a[1], out w)) ui.Town.QaBuild(w); }
            else if (a[0] == "hint") OnHintClicked();
            else if (a[0] == "pliers") OnPliersClicked();
            else if (a[0] == "slot") OnExtraSlotClicked();
            else if (a[0] == "revive") OnReviveClicked();
        }

        private string QaStoreInfo()
        {
            return "{\"rebuild\":" + Rebuild.QaInfo() + ",\"gift\":" + (Shop.GiftReady ? "true" : "false") + ",\"adsLeft\":" + Shop.AdsLeft
                + ",\"armed\":" + (grid.PliersArmed ? "true" : "false") + ",\"state\":\"" + state + "\",\"moves\":" + movesLeft + ",\"slots\":" + track.MaxSlots
                + ",\"shop\":" + (ui.Shop != null ? ui.Shop.QaInfo() : "null") + ",\"town\":" + (ui.Town != null ? ui.Town.QaInfo() : "null") + "}";
        }
    }
}
