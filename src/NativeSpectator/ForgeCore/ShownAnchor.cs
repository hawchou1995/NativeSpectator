using Enemies;
using Player;
using UnityEngine;

namespace ForgeCore;

public readonly struct ShownAnchor
{
	public AnchorKind Kind { get; }

	public PlayerAgent? Player { get; }

	public EnemyAgent? Enemy { get; }

	public Transform? Node { get; }

	public ShownAnchor(AnchorKind kind, PlayerAgent? player, EnemyAgent? enemy, Transform? node)
	{
		Kind = kind;
		Player = player;
		Enemy = enemy;
		Node = node;
	}
}
