using Assets.Members.HJH._02.Scripts.Char.Character;
using UnityEngine;

namespace Assets.Members.HJH._02.Scripts.UI
{
    public class PickCampStage : MonoBehaviour
    {
        [SerializeField, Tooltip("씬에 배치한 캐릭터들. 고른 캐릭터만 켜짐")] private PickCamper[] campers;

        public bool HasSeats => campers != null && campers.Length > 0;

        public void Populate(CharacterData[] roster)
        {
            if (campers == null)
                return;
            foreach (PickCamper camper in campers)
            {
                if (camper != null)
                    camper.gameObject.SetActive(false);
            }
        }

        public void Highlight(int selected)
        {
            if (campers == null)
                return;
            foreach (PickCamper camper in campers)
            {
                if (camper != null)
                    camper.gameObject.SetActive(camper.RosterIndex == selected);
            }
        }
    }
}
