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

        /// <summary>4×4。位置 3 と 7 は 3 ターン目に取るペア。</summary>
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
            "入札額が全員同時に公開されました。いちばん高いあなたが落札です。\n支払ったチップは場から消えます。誰が落札しても同じです。",
            // 5 操作: 2 枚目
            "落札したので 2 枚目をめくれます。\n光っているカードが相方です。めくってペアを取りましょう。",
            // 6 説明: ペア
            "ペア獲得！ 10 点です。\n次は先生の手番。手番は成功しても失敗しても順番に回ります。",
            // 7 操作: 相手の手番で入札
            "先生が 1 枚目をめくりました。手番でなくても入札できます。\n相方を覚えていないので、0 枚のまま「入札する」で様子を見ましょう。",
            // 8 説明: 先生の支払いと利息
            "先生が 2 枚で落札しましたが、はずれでした。払った 2 枚は場から消えます。\n全員の手番が 1 周したので「利息」として全員に 1 枚配られました。",
            // 9 操作: 1 枚目
            "もう一度あなたの手番です。\n光っているカードをめくりましょう。",
            // 10 操作: 入札 5
            "先生も相方を狙っています。ペアは 10 点なので、5 枚払っても 5 点の得です。\n「＋」で 5 枚にして入札してください。",
            // 11 操作: ペア
            "落札しました（5 枚は場から消えます）。\n光っている相方をめくって、ペアを取りましょう！",
            // 12 説明: 履歴
            "ペア獲得！\n右の「入札の履歴」には、誰がいくら入札したかが残ります。\n高く入札する人は場所を覚えているかも。読み合いに使いましょう。",
            // 13 完了
            "これで基本はおしまいです！\n残ったチップも得点です。ペアの 10 点と見比べて、払いすぎないように入札しましょう。",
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
