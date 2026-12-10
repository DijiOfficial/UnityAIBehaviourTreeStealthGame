using System;
using Unity.Behavior;
using UnityEngine;
using Unity.Properties;

#if UNITY_EDITOR
[CreateAssetMenu(menuName = "Behavior/Event Channels/OnPlayerDetectedEvent")]
#endif
[Serializable, GeneratePropertyBag]
[EventChannelDescription(name: "OnPlayerDetectedEvent", message: "Agent has spotted Player", category: "Events", id: "4d0cde58a4df077d503aec934a4ca8cb")]
public sealed partial class OnPlayerDetectedEvent : EventChannel { }

