using System;
using System.Linq;
using MineDemo.Hunting;
using MineDemo.Player;
using MineDemo.World;
using UnityEngine;

namespace MineDemo.UI
{
    [DisallowMultipleComponent]
    public sealed class HuntReturnReport : MonoBehaviour
    {
        [SerializeField] private GameObject reportPrefab;
        private MineDemo.VFX.FieldReport report;
        private PlayerInputController input;
        private Action afterClose;
        public MineDemo.VFX.FieldReport Report => report;
        public bool Showing => report != null && report.gameObject.activeSelf;
        public HuntTrip.Report Shown { get; private set; }
        public int Opened { get; private set; }

        private void OnEnable() => ScenePortal.BeforeLeavingToHub = Gate;
        private void OnDisable() { if (ScenePortal.BeforeLeavingToHub == Gate) ScenePortal.BeforeLeavingToHub = null; }

        private bool Gate(Action proceed)
        {
            if (reportPrefab == null || Showing) return Showing;
            HuntTrip.End();
            var trip = HuntTrip.Take();
            if (trip == null) return false;
            afterClose = proceed;
            Show(trip);
            if (!Showing) { afterClose = null; return false; }
            return true;
        }

        public void Show(HuntTrip.Report trip)
        {
            if (trip == null || reportPrefab == null) return;
            if (report == null)
            {
                var go = Instantiate(reportPrefab, transform); go.name = "Hunt Report";
                report = go.GetComponentInChildren<MineDemo.VFX.FieldReport>(true);
                if (report == null) { Destroy(go); return; }
                report.Closed += OnClosed;
            }
            input = FindAnyObjectByType<PlayerInputController>();
            if (input != null) input.SetGameplayBlocked(this, true);
            var clock = FindAnyObjectByType<HubTimeOfDay>();
            int day = clock != null ? clock.Day : 1;
            var loot = trip.loot.Select(l => new MineDemo.VFX.FieldReport.Loot { name = l.item.DisplayName, icon = l.item.Sprite, count = l.count }).ToArray();
            report.ShowHunt($"Ngày {day} · {HudController.Weekday(day)}", trip.region, Mathf.RoundToInt(trip.seconds), trip.metres, trip.kills, trip.kg,
                trip.trophy, trip.trophyIcon, trip.kills > 0 ? $"Con mồi lớn nhất · {trip.kills} con hạ được" : "Chưa hạ được con nào", loot);
            Shown = trip; Opened++;
        }

        private void OnClosed()
        {
            if (input != null) input.SetGameplayBlocked(this, false);
            var next = afterClose; afterClose = null;
            next?.Invoke();
        }

        private void OnDestroy() { if (report != null) report.Closed -= OnClosed; if (input != null) input.SetGameplayBlocked(this, false); }
    }
}
