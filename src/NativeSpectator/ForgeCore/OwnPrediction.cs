using UnityEngine;

namespace ForgeCore;

internal readonly record struct OwnPrediction(Dam_EnemyDamageBase Enemy, long Key, Vector3 Position, float Damage, float Before, bool Kill, uint EnemyType, bool Confirmable);
