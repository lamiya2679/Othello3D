// HumanPlayerController.cs - mouse input for the human player: hover preview (ghost disc),
// click on a legal square to play. Clicks over UI panels are ignored.
using OthelloCore;
using UnityEngine;
using UnityEngine.EventSystems;

namespace OthelloArena
{
    public class HumanPlayerController : MonoBehaviour
    {
        public GameManager game;
        public OthelloBoard3D board3D;
        public Camera cam;
        int hover = -1;
        public int ForcedHover = -1;     // used only by the automatic screenshot run

        void Update()
        {
            if (game == null || !game.IsHumanTurn)
            {
                if (hover != -1) { hover = -1; board3D.ShowGhost(-1, 0); }
                return;
            }
            int sq = ForcedHover >= 0 ? ForcedHover : -1;
            bool overUI = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
            if (sq < 0 && !overUI) sq = board3D.SquareAt(cam, Input.mousePosition);
            if (sq >= 0 && !game.Board.IsLegal(sq)) sq = -1;
            if (sq != hover)
            {
                hover = sq;
                board3D.ShowGhost(sq, game.Board.ToMove);
                if (sq >= 0) AudioManager.Instance?.Play(Sfx.Hover);
            }
            if (Input.GetMouseButtonDown(0) && !overUI && hover >= 0)
            {
                int pick = hover;
                hover = -1;
                board3D.ShowGhost(-1, 0);
                game.HumanMove(pick);
            }
        }
    }
}
