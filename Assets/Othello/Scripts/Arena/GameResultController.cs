// GameResultController.cs - the Game Results screen: winner, final score, real match statistics
// (moves, duration, average AI thinking time, nodes searched, engine used), the tournament score
// for AI vs AI series, where the CSV row was saved, and the next actions.
using OthelloCore;
using UnityEngine;
using UnityEngine.UI;

namespace OthelloArena
{
    public class GameResultController : UIScreen
    {
        public override CamPose Pose => CamPose.Results;
        Text title, detail, table, series, saved;
        Button nextBtn, againBtn;

        protected override void Build()
        {
            var p = UIFactory.Panel(root, "ResultPanel", 560, 30, 800, 560, 0.93f);
            UIFactory.GoldFrame(p);
            UIFactory.Icon(p, "♛", 54, Palette.GoldLight).rectTransform.SetParent(p, false);
            var crown = p.Find("Icon") as RectTransform;
            UIFactory.Place(crown, 360, 6, 80, 60);
            title = UIFactory.Label(p, "", 0, 58, 800, 80, 60, Palette.GoldLight, TextAnchor.MiddleCenter, true, FontStyle.Bold);
            UIFactory.AddShadow(title, 3);
            detail = UIFactory.Label(p, "", 0, 136, 800, 44, 30, Color.white, TextAnchor.MiddleCenter, true);
            series = UIFactory.Label(p, "", 0, 180, 800, 36, 24, Palette.GoldLight, TextAnchor.MiddleCenter, true);
            table = UIFactory.Label(p, "", 60, 222, 680, 250, 21, Palette.Ivory, TextAnchor.UpperLeft);
            saved = UIFactory.Label(p, "", 40, 486, 720, 60, 17, Palette.Muted, TextAnchor.UpperCenter);

            float y = 990, x = 300;
            againBtn = UIFactory.Btn(root, "Play Again", x, y, 280, 64, () => game.Restart(), UIFactory.ButtonStyle.Green, "↻", 26); x += 300;
            nextBtn = UIFactory.Btn(root, "Next Game", x - 300, y, 280, 64, () => game.NextSeriesGame(), UIFactory.ButtonStyle.Green, "▶", 26);
            UIFactory.Btn(root, "Replay Match", x, y, 280, 64, () => { if (game.LastResult != null) game.StartReplay(game.LastResult.record); }, UIFactory.ButtonStyle.Dark, "⟲", 26); x += 300;
            UIFactory.Btn(root, "Statistics", x, y, 280, 64, () => ui.Show(UIScreenId.Stats), UIFactory.ButtonStyle.Dark, "▤", 26); x += 300;
            UIFactory.Btn(root, "Main Menu", x, y, 280, 64, () => game.QuitToMenu(), UIFactory.ButtonStyle.Ghost, "⌂", 26);
        }

        public override void OnShow()
        {
            var r = game.LastResult;
            if (r == null) return;
            title.text = UIFactory.Esc(r.title);
            title.color = r.title == "Defeat" ? Palette.Hex(0xE58A96) : Palette.GoldLight;
            detail.text = UIFactory.Esc(r.detail);
            var rec = r.record;
            int moves = 0, passes = 0;
            foreach (int m in rec.moves) { if (m >= 0) moves++; else passes++; }
            string Side(int color)
            {
                var st = game.Stats[color];
                string who = UIFactory.Esc(game.NameOf(color));
                if (game.IsHuman(color)) return $"{(color == Rules.Black ? "●" : "○")} {who}: {(color == Rules.Black ? r.blackDiscs : r.whiteDiscs)} discs · time {st.clock:0}s";
                return $"{(color == Rules.Black ? "●" : "○")} {who}: {(color == Rules.Black ? r.blackDiscs : r.whiteDiscs)} discs · " +
                       $"avg {st.AvgMs:0.0} ms/move · {st.nodes:N0} nodes · {st.Engine}";
            }
            table.text = Side(Rules.Black) + "\n" + Side(Rules.White) + "\n\n" +
                         $"Moves played: {moves}   ·   passes: {passes}   ·   duration: {rec.seconds:0}s\n" +
                         $"Search depth: {rec.depth}" + (game.Config.mode == GameMode.HumanVsAI ? $"   ·   undos: {rec.undos}" : "");
            bool aivai = game.Config.mode == GameMode.AIVsAI;
            series.text = aivai ? $"Tournament: {game.Config.profileA.heuristic} {game.SeriesWins[0]} : {game.SeriesWins[1]} {game.Config.profileB.heuristic}" +
                                  (game.SeriesWins[2] > 0 ? $" ({game.SeriesWins[2]} draws)" : "") +
                                  (game.SeriesFinished ? "   ·   final" : $"   ·   game {game.SeriesIndex + 1} of {game.Config.seriesGames}") : "";
            saved.text = r.csvPath != null ? "Result saved to " + r.csvPath + "\n(also kept in Match History for replay)"
                                           : "Saved in Match History. AI vs AI demo games are not part of the 600-game Python experiment.";
            nextBtn.gameObject.SetActive(aivai && !game.SeriesFinished);
            againBtn.gameObject.SetActive(!(aivai && !game.SeriesFinished));
        }

        public override void OnEscape() => game.QuitToMenu();
    }
}
