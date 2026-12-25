using LastLight.Core;
using UnityEngine;

namespace LastLight.World
{

    public class ReadableNote : MonoBehaviour
    {
        [SerializeField] private string noteTitle = "Case Note";
        [TextArea(4, 12)]
        [SerializeField] private string noteBody = "";

        public string NoteTitle => noteTitle;
        public string NoteBody => noteBody;

        public void OpenNote()
        {
            GameEvents.RaiseNoteOpened(noteTitle, noteBody);
        }
    }
}
