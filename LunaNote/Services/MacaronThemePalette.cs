using System.Windows.Media;

namespace LunaNote.Services
{
    public static class MacaronThemePalette
    {
        public static Color GetPrimaryColor(int index)
        {
            return index switch
            {
                0 => Color.FromRgb(0xA7, 0xC7, 0xE7), // 奶油蓝
                1 => Color.FromRgb(0xF4, 0xC2, 0xC2), // 樱花粉
                2 => Color.FromRgb(0xBD, 0xEC, 0xC8), // 薄荷绿
                3 => Color.FromRgb(0xD7, 0xC6, 0xF5), // 薰衣草紫
                4 => Color.FromRgb(0xFF, 0xD3, 0xB6), // 蜜桃橙
                5 => Color.FromRgb(0xF6, 0xEA, 0xC2), // 柠檬奶油
                _ => Color.FromRgb(0xA7, 0xC7, 0xE7)
            };
        }

        public static Color GetAccentColor(int index)
        {
            return index switch
            {
                0 => Color.FromRgb(0xB5, 0xEA, 0xD7), // 马卡龙青
                1 => Color.FromRgb(0xFF, 0xB7, 0xC5), // 草莓奶霜
                2 => Color.FromRgb(0xC7, 0xB8, 0xEA), // 香芋紫
                3 => Color.FromRgb(0xFF, 0xF1, 0xB6), // 柚子黄
                4 => Color.FromRgb(0xC9, 0xD6, 0xDF), // 云朵灰蓝
                _ => Color.FromRgb(0xB5, 0xEA, 0xD7)
            };
        }

        public static string GetPrimaryName(int index)
        {
            return index switch
            {
                0 => "奶油蓝",
                1 => "樱花粉",
                2 => "薄荷绿",
                3 => "薰衣草紫",
                4 => "蜜桃橙",
                5 => "柠檬奶油",
                _ => "奶油蓝"
            };
        }

        public static string GetAccentName(int index)
        {
            return index switch
            {
                0 => "马卡龙青",
                1 => "草莓奶霜",
                2 => "香芋紫",
                3 => "柚子黄",
                4 => "云朵灰蓝",
                _ => "马卡龙青"
            };
        }
    }
}
