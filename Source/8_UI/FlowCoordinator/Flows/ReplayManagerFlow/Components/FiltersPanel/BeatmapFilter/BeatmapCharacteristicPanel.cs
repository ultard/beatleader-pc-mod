using System;
using System.Collections.Generic;
using System.Linq;
using Reactive;
using Reactive.BeatSaber;
using Reactive.BeatSaber.Components;
using Reactive.Yoga;
using TMPro;
using UnityEngine;

namespace BeatLeader.UI.Hub {
    internal class BeatmapCharacteristicPanel : ReactiveComponent {
        #region Construct

        public event Action<BeatmapCharacteristic>? CharacteristicSelectedEvent;

        private BsSegmentedControl<BeatmapCharacteristic?> _segmentedControl = null!;
        private Label _emptyLabel = null!;

        protected override GameObject Construct() {
            return new Layout {
                    FlexItem = {
                        Size = new() { x = 52f, y = 6f },
                        Margin = 0.5f
                    },

                    Children = {
                        new BsSegmentedControl<BeatmapCharacteristic?> {
                            FlexController = {
                                Padding = 1f
                            },

                            FlexItem = {
                                FlexGrow = 1f,
                                FlexShrink = 1f,
                                Size = new() { y = 100.pct }
                            },

                            Enabled = false,
                            Items = new Dictionary<BeatmapCharacteristic?, BsSegmentedControlItem>(),
                            Key = null,
                            OnKeyChanged = x => {
                                if (x.HasValue) CharacteristicSelectedEvent?.Invoke(x.Value);
                            }
                        }.Bind(ref _segmentedControl),

                        new Label {
                            FlexItem = {
                                Position = 0f,
                                PositionType = PositionType.Absolute
                            },

                            Text = "No Characteristics",
                            Alignment = TextAlignmentOptions.Midline,
                            Color = BeatSaberStyle.SecondaryTextColor
                        }.Bind(ref _emptyLabel)
                    }
                }
                .AsFlexGroup()
                .Use();
        }

        #endregion

        #region SetData

        public void SetData(IReadOnlyList<BeatmapCharacteristic>? characteristics) {
            _emptyLabel.Enabled = characteristics == null;
            _segmentedControl.Enabled = characteristics != null;

            if (characteristics != null) {
                var collection = SongCore.Loader.beatmapCharacteristicCollection;
                _segmentedControl.Items = characteristics.ToDictionary(
                    static x => (BeatmapCharacteristic?)x,
                    x => new BsSegmentedControlItem(null, collection.GetBeatmapCharacteristicIcon(x))
                );

                _segmentedControl.Key = characteristics[0];
            }
        }

        #endregion
    }
}