namespace ForgeCore;

public static class EnemyAlerts
{
	private const int Hibernate = 14;

	private const int HibernateWakeUp = 15;

	private const int StuckInGlue = 17;

	public static EnemyAlert Settle(EnemyAlert mode, int locomotion)
	{
		if (mode != 0)
		{
			switch (locomotion)
			{
			case 0:
				break;
			case 14:
				return EnemyAlert.Sleeping;
			case 15:
				return EnemyAlert.Awake;
			default:
				if (mode != EnemyAlert.Sleeping || locomotion == 17)
				{
					return mode;
				}
				return EnemyAlert.Hunting;
			}
		}
		return mode;
	}
}
