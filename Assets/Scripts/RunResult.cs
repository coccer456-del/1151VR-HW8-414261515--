public static class RunResult
{
    public static int stars, totalStars, falls;
    public static float seconds;
    public static bool completed;
    public static void Reset()
    {
        stars = totalStars = falls = 0;
        seconds = 0;
        completed = false;
    }
    public static string Format(float time)
    {
        int sec = (int)time;
        return string.Format("{0:00}:{1:00}", sec / 60, sec % 60);
    }
}
