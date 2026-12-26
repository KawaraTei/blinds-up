using System;
using System.IO;
using BlindsUp.Domain;
using BlindsUp.View;

namespace BlindsUp.Presentation {
    public class BlindStructureEditorPresenter {
        private readonly TournamentTimerModel model;
        private readonly BlindStructureEditorView view;
        private readonly BlindStructureListView list;
        private string originalName;
        private bool fromList;

        public event Action opened;
        public event Action closed;

        public BlindStructureEditorPresenter(TournamentTimerModel model, BlindStructureEditorView view, BlindStructureListView list) {
            this.model = model;
            this.view = view;
            this.list = list;
            view.SetActive(false);
            list.SetActive(false);
            list.closeRequested += Close;
            list.editRequested += name => Edit(name, true);
            list.selectRequested += name => {
                if (TrySave(() => model.SelectStructure(name), list.ShowError)) {
                    Close();
                }
            };
            list.deleteRequested += name => {
                if (TrySave(() => model.DeleteStructure(name), list.ShowError)) {
                    ShowList();
                }
            };
            view.saveRequested += Save;
            view.refreshRequested += Render;
            view.closeRequested += CancelEdit;
        }

        public void ShowList() {
            opened?.Invoke();
            view.SetActive(false);
            list.SetActive(true);
            list.Render(model.GetStructures(), model.ActiveName);
        }

        public void EditActive() {
            Edit(model.ActiveName, false);
        }

        private void Edit(string name, bool fromList) {
            this.fromList = fromList;
            originalName = name;
            opened?.Invoke();
            list.SetActive(false);
            view.SetActive(true);
            Render();
        }

        private void Render() {
            view.Render(model.GetEditableStructure(originalName));
        }

        private void Save(BlindStructure edited, bool asCopy) {
            if (TrySave(() => model.SaveStructure(originalName, edited, asCopy), view.ShowError)) {
                Close();
            }
        }

        private static bool TrySave(Action action, Action<string> showError) {
            try {
                action();
                return true;
            }
            catch (ArgumentException exception) {
                showError(exception.Message);
            }
            catch (Exception exception) when (exception is IOException || exception is UnauthorizedAccessException) {
                showError("Could not save. Check storage and try again.");
            }
            return false;
        }

        private void CancelEdit() {
            if (fromList) {
                ShowList();
            }
            else {
                Close();
            }
        }

        private void Close() {
            view.SetActive(false);
            list.SetActive(false);
            closed?.Invoke();
        }
    }
}
