using System.Collections.Generic;
using CardGame.Core;

namespace CardGame.App.Tutorial
{
    /// <summary>練習試合の 1 ターン分の台本（003 plan.md の表）。</summary>
    public readonly struct TutorialTurn
    {
        public int TurnPlayer { get; }
        public int First { get; }
        public int PlayerBid { get; }
        public int TeacherBid { get; }
        public int Second { get; }
        public bool ExpectMatch { get; }

        public TutorialTurn(int turnPlayer, int first, int playerBid, int teacherBid, int second, bool expectMatch)
        {
            TurnPlayer = turnPlayer;
            First = first;
            PlayerBid = playerBid;
            TeacherBid = teacherBid;
            Second = second;
            ExpectMatch = expectMatch;
        }
    }

    /// <summary>練習試合の盤面・台本・説明文。</summary>
    public static class TutorialScript
    {
        public const string PlayerName = "あなた";
        public const string TeacherName = "先生";

        /// <summary>4×4。位置 3 と 7 が金庫の図柄。</summary>
        public static readonly int[] Layout = { 0, 1, 2, 3, 0, 1, 2, 3, 4, 5, 6, 7, 4, 5, 6, 7 };

        public static readonly TutorialTurn[] Turns =
        {
            new TutorialTurn(turnPlayer: 0, first: 0, playerBid: 3, teacherBid: 1, second: 4, expectMatch: true),
            new TutorialTurn(turnPlayer: 1, first: 1, playerBid: 0, teacherBid: 2, second: 9, expectMatch: false),
            new TutorialTurn(turnPlayer: 0, first: 3, playerBid: 5, teacherBid: 4, second: 7, expectMatch: true),
        };

        public static readonly IReadOnlyList<string> Messages = new[]
        {
            // 1 説明
            "ようこそ！ めくりオークションは、ペアを集めつつチップも残すゲームです。\n得点 = ペア × 10 ＋ 残りのチップ。\nまずは先生と練習してみましょう。",
            // 2 操作: 1 枚目
            "あなたの手番です。\n光っているカードをめくりましょう。\nめくった絵柄の相方を当てる権利を、全員で入札します。",
            // 3 操作: 入札
            "相方の場所を覚えていれば高く入札します。\n今回は「＋」を 3 回押して 3 枚で入札してください。\n入札額は全員が伏せて決めます。",
            // 4 説明: 結果
            "入札額が全員同時に公開されました。いちばん高いあなたが落札です。\n自分の手番で自分が落札すると、支払ったチップは左下の「金庫」に貯まります。",
            // 5 操作: 2 枚目
            "落札したので 2 枚目をめくれます。\n光っているカードが相方です。めくってペアを取りましょう。",
            // 6 説明: ペア
            "ペア獲得！ 10 点です。\n次は先生の手番。手番は成功しても失敗しても順番に回ります。",
            // 7 操作: 相手の手番で入札
            "先生が 1 枚目をめくりました。手番でなくても入札できます。\n相方を覚えていないので、0 枚のまま「入札する」で様子を見ましょう。\n手番でない人が落札すると、支払いは手番の人に渡ります。",
            // 8 説明: 金庫と利息
            "先生が自分で落札したので、2 枚も金庫へ（金庫 5 枚）。\n全員の手番が 1 周したので「利息」として全員に 1 枚配られました。",
            // 9 操作: 金庫をめくる
            "あなたの手番です。光っているカードは「金庫」の絵柄。\n金庫のペアを取ると、金庫の中身をすべて手に入れられます。めくりましょう。",
            // 10 操作: 入札 5
            "金庫が懸かると入札が熱くなります。先生も狙っています。\n「＋」で 5 枚にして入札してください。",
            // 11 操作: 金庫のペア
            "落札しました（5 枚も金庫へ入り、金庫は 10 枚）。\n光っている相方をめくって、金庫を開けましょう！",
            // 12 説明: 総取りと履歴
            "金庫を開けて 10 枚を総取り！\n右の「入札の履歴」には、誰がいくら入札したかが残ります。\n高く入札する人は場所を覚えているかも。読み合いに使いましょう。",
            // 13 完了
            "これで基本はおしまいです！\n金庫は最後のペアでも開きます。最後まで競り合いましょう。",
        };

        public static int StepCount => Messages.Count;

        public static MatchConfig CreateConfig() => new MatchConfig(new[]
        {
            new SeatConfig(0, PlayerName, PlayerKind.Human),
            new SeatConfig(1, TeacherName, PlayerKind.Cpu, CpuDifficulty.Normal),
        });

        public static Match CreateMatch(MatchConfig config) => Match.StartWith(config, Board.FromSymbols(4, 4, Layout), 0);
    }
}
