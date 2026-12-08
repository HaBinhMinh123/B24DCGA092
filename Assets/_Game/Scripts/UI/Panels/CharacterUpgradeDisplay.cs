using System;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace MineDemo.VFX
{
    public sealed class CharacterUpgradeDisplay : MonoBehaviour
    {
        public enum Attribute { Vitality, Endurance, Strength, Defense, Capacity }

        [Serializable]
        public struct AttributeSnapshot
        {
            public int invested;
            public float current, next;
        }

        [Serializable]
        public sealed class Row
        {
            public Image surface;
            public Image accent;
            public TMP_Text invested, current, next, selectionLabel;
            public Button select;
        }

        public Row[] rows;
        public TMP_Text levelLabel, xpLabel, pointsLabel, summary, confirmLabel;
        public Image xpFill;
        public Button confirm, close;
        public CharacterUpgradeFeedback feedback;
        public event Action<Attribute> SpendRequested;
        public event Action CloseRequested;
        readonly AttributeSnapshot[] state = new AttributeSnapshot[5];
        static readonly string[] Names = { "Thể chất", "Thể lực", "Sức mạnh", "Phòng thủ", "Sức mang" };
        static readonly string[] Units = { " HP", " NL", "%", "%", " kg" };
        static readonly string[] Details = { "máu tối đa", "năng lượng tối đa", "sát thương vũ khí", "giảm sát thương", "sức mang" };
        static readonly string[] GainSuffixes = { "", "", "%", "%", " kg" };
        UnityAction[] selectors;
        int points, selected = -1;
        bool pending, rejected;
        AttributeSnapshot requestedBefore;
        int requestedIndex;

        void OnEnable() => Bind();
        void OnDisable()
        {
            if (selectors != null)
            {
                for (int i = 0; i < selectors.Length; i++) rows[i].select.onClick.RemoveListener(selectors[i]);
                confirm.onClick.RemoveListener(Confirm);
                close.onClick.RemoveListener(RequestClose);
                selectors = null;
            }
            pending = rejected = false;
            selected = -1;
            if (feedback) feedback.Clear();
        }

        public void Bind()
        {
            if (selectors != null) return;
            selectors = new UnityAction[rows.Length];
            for (int i = 0; i < rows.Length; i++)
            {
                int index = i;
                selectors[i] = () => Select((Attribute)index);
                rows[i].select.onClick.AddListener(selectors[i]);
            }
            confirm.onClick.AddListener(Confirm);
            close.onClick.AddListener(RequestClose);
            Refresh();
        }

        public void SetSnapshot(int level, int xp, int xpToNext, int unspent, AttributeSnapshot[] attributes, bool maxLevel = false)
        {
            if (attributes == null || attributes.Length != state.Length)
                throw new ArgumentException("Five attribute snapshots are required.", nameof(attributes));
            points = Mathf.Max(0, unspent);
            Array.Copy(attributes, state, state.Length);
            levelLabel.text = Mathf.Max(1, level).ToString("00");
            xpLabel.text = maxLevel ? "Cấp tối đa" : $"{Mathf.Max(0, xp)} / {Mathf.Max(0, xpToNext)} XP";
            xpFill.fillAmount = maxLevel ? 1 : xpToNext > 0 ? Mathf.Clamp01(xp / (float)xpToNext) : 0;
            Refresh();
        }

        bool HasGain(int index)
        {
            if (index < 0 || index >= state.Length) return false;
            var value = state[index];
            return !float.IsInfinity(value.next) && !float.IsInfinity(value.current) && value.next > value.current + .0001f;
        }

        bool CanSpend(int index) => points > 0 && HasGain(index);

        public void Select(Attribute attribute)
        {
            int index = (int)attribute;
            if (pending || index < 0 || index >= state.Length) return;
            selected = index;
            rejected = false;
            Refresh();
            if (feedback)
                feedback.Selected(index, Names[index], points, HasGain(index));
        }

        public void Confirm()
        {
            if (pending || !CanSpend(selected) || SpendRequested == null) { NotifyUnavailable(); return; }
            requestedBefore = state[selected];
            requestedIndex = selected;
            pending = true;
            rejected = false;
            Refresh();
            if (feedback) feedback.Waiting(selected);
            SpendRequested.Invoke((Attribute)selected);
        }

        public void ResolveSpend(bool accepted)
        {
            if (!pending) return;
            pending = false;
            rejected = !accepted;
            Refresh();
            if (feedback)
            {
                float actual = state[requestedIndex].current - requestedBefore.current;
                float gain = actual > .0001f ? actual : requestedBefore.next - requestedBefore.current;
                string sign = requestedIndex == (int)Attribute.Defense ? "−" : "+";
                string amount = sign + Format(gain) + Units[requestedIndex];
                string detail = requestedIndex == (int)Attribute.Defense
                    ? $"Giảm {Format(gain)}% sát thương nhận vào"
                    : $"+{Format(gain)}{GainSuffixes[requestedIndex]} {Details[requestedIndex]}";
                feedback.Resolved(requestedIndex, accepted, Names[requestedIndex], amount, detail, points);
            }
        }

        public void NotifyUnavailable()
        {
            if (!feedback) return;
            if (pending) feedback.Hint("ĐANG XÁC NHẬN", "Vui lòng chờ kết quả nâng chỉ số.");
            else if (points == 0) feedback.Hint("HẾT ĐIỂM CHỈ SỐ", "Lên cấp để nhận thêm điểm.");
            else if (selected < 0) feedback.Hint("CHỌN MỘT CHỈ SỐ", "Chọn hàng muốn nâng trước.");
            else if (!HasGain(selected)) feedback.Hint("ĐÃ ĐẠT GIỚI HẠN", Names[selected] + " không thể tăng thêm.");
            else feedback.Hint("CHƯA THỂ NÂNG", "Thử lại sau khi dữ liệu sẵn sàng.");
        }

        void RequestClose()
        {
            if (CloseRequested != null) WindowMotion.CloseView(gameObject, () => CloseRequested?.Invoke());
        }

        void Refresh()
        {
            pointsLabel.text = points.ToString();
            for (int i = 0; i < rows.Length; i++)
            {
                bool chosen = i == selected;
                bool hasGain = HasGain(i);
                var row = rows[i];
                row.surface.color = chosen ? new Color32(62, 72, 49, 255) : new Color32(58, 44, 33, 255);
                if (row.accent) row.accent.enabled = chosen;
                row.invested.text = Mathf.Max(0, state[i].invested).ToString("00");
                string sign = i == (int)Attribute.Defense ? "−" : "+";
                row.current.text = sign + Format(state[i].current) + Units[i];
                row.next.text = hasGain ? sign + Format(state[i].next) + Units[i] : "Tối đa";
                row.next.color = hasGain ? new Color32(206, 226, 175, 255) : new Color32(174, 156, 130, 255);
                row.select.interactable = !pending;
                if (row.selectionLabel) row.selectionLabel.text = chosen ? "Đã chọn" : "Xem";
            }
            confirm.interactable = !pending && CanSpend(selected);
            if (confirmLabel)
            {
                if (points == 0) confirmLabel.text = "Hết điểm";
                else if (selected >= 0 && !HasGain(selected)) confirmLabel.text = "Đạt giới hạn";
                else confirmLabel.text = "Dùng 1 điểm";
            }
            if (pending) summary.text = "Đang xác nhận nâng chỉ số…";
            else if (rejected) summary.text = "Chưa thể nâng chỉ số. Thử lại.";
            else if (selected >= 0 && !HasGain(selected)) summary.text = $"{Names[selected]} đã đạt giới hạn.";
            else if (selected >= 0)
                summary.text = $"Mỗi điểm  ·  +{Format(state[selected].next - state[selected].current)}{GainSuffixes[selected]} {Details[selected]}";
            else summary.text = "Chọn một chỉ số để xem mức tăng.";
        }

        static string Format(float value) => float.IsNaN(value) || float.IsInfinity(value) ? "—" : Mathf.Max(0, value).ToString("0.#");
    }
}
