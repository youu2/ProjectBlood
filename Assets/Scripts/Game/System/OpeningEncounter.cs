namespace ProjectBlood
{
    /// <summary>第一关普通房的固定遭遇节奏。元素为波次，整数为 EnemyFactory 分值。</summary>
    public static class OpeningEncounter
    {
        // 第一房让玩家先面对基础近战敌人。后续房逐波引入远程单位，
        // 关卡后段用少量混编制造目标优先级，保持总敌人数受控。
        private static readonly int[][][] FirstFloor =
        {
            new[] { new[] { 1, 1, 1 } },
            new[] { new[] { 1, 1 }, new[] { 1, 2 } },
            new[] { new[] { 1, 1, 2 }, new[] { 1, 2 } },
        };

        /// <summary>
        /// 获取第一关指定普通房的遭遇计划。clearedNormalRooms 为本层已完成普通房数，
        /// 入口后的第一房传 0。返回 null 表示使用现有关卡随机生成逻辑。
        /// </summary>
        public static int[][] Plan(int difficulty, int clearedNormalRooms)
        {
            if (difficulty != 0 || clearedNormalRooms < 0 || clearedNormalRooms >= FirstFloor.Length)
                return null;

            var template = FirstFloor[clearedNormalRooms];
            var copy = new int[template.Length][];
            for (int wave = 0; wave < template.Length; wave++)
                copy[wave] = (int[])template[wave].Clone();
            return copy;
        }
    }
}
