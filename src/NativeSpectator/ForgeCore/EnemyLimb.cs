using Enemies;
using UnityEngine;

namespace ForgeCore;

public readonly record struct EnemyLimb(Collider Collider, EnemyAgent Enemy);
