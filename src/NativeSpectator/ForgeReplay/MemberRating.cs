namespace ForgeReplay;

internal sealed record MemberRating(RatingState State, int Grade, double? Score, DimensionScore[] Dimensions)
{
	internal static MemberRating Rate(RatingTable table, MemberValues member)
	{
		double[] array = new double[RatingMetrics.Dimensions.Length];
		int[] array2 = new int[array.Length];
		bool[] array3 = new bool[array.Length];
		for (int i = 0; i < RatingMetrics.All.Length; i++)
		{
			double? num = member.Value[i];
			if (num.HasValue)
			{
				double valueOrDefault = num.GetValueOrDefault();
				RatingMetric ratingMetric = RatingMetrics.All[i];
				array[ratingMetric.Dimension] += table.Score(i, valueOrDefault);
				array2[ratingMetric.Dimension]++;
				array3[ratingMetric.Dimension] |= ((member.Estimated >> i) & 1) != 0;
			}
		}
		DimensionScore[] array4 = new DimensionScore[array.Length];
		double num2 = 0.0;
		int num3 = 0;
		for (int j = 0; j < array4.Length; j++)
		{
			array4[j] = ((array2[j] == 0) ? new DimensionScore(null, Estimated: false) : new DimensionScore(array[j] / (double)array2[j], array3[j]));
			if (array2[j] != 0)
			{
				num2 += array[j] / (double)array2[j];
				num3++;
			}
		}
		if (num3 < table.MinDimensions)
		{
			return new MemberRating(RatingState.TooFewDimensions, -1, null, array4);
		}
		double num4 = num2 / (double)num3;
		return new MemberRating(RatingState.Rated, table.GradeOf(num4), num4, array4);
	}
}
