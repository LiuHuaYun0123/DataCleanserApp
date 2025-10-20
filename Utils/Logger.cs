using System;

namespace ProductDataIngestion.Utils
{
    public static class Logger
    {
        /// <summary>
        /// 情報レベルのメッセージをコンソールに出力します。
        /// </summary>
        /// <param name="message">出力したいメッセージ</param>
        public static void Info(string message)
        {
            // [日時] [INFO] メッセージ の形式で出力します
            Console.WriteLine($"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] [INFO] {message}");
        }

        /// <summary>
        /// 警告レベルのメッセージをコンソールに黄色で出力します。
        /// </summary>
        /// <param name="message">出力したいメッセージ</param>
        public static void Warn(string message)
        {
            Console.ForegroundColor = ConsoleColor.Yellow; // 文字色を黄色に設定
            Console.WriteLine($"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] [WARN] {message}");
            Console.ResetColor(); // 文字色を元に戻す
        }

        /// <summary>
        /// エラーレベルのメッセージをコンソールに赤色で出力します。
        /// </summary>
        /// <param name="message">出力したいメッセージ</param>
        public static void Error(string message)
        {
            Console.ForegroundColor = ConsoleColor.Red; // 文字色を赤色に設定
            Console.WriteLine($"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] [ERROR] {message}");
            Console.ResetColor(); // 文字色を元に戻す
        }
    }
}