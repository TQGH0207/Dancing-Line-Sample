using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "HitTimingPositionConfig", menuName = "Osu/HitTimingPositionConfig")]
public class HitTimingPositionConfig : ScriptableObject
{
    public List<float> times = new List<float>();          // ∫¡√Î
    public List<Vector3> positions = new List<Vector3>();  // ∂‘”¶Œª÷√
}