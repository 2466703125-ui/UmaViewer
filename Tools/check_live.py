"""Run from project root. Compare shipped Live code and scenes with upstream."""
from pathlib import Path
import subprocess

tag = "79d0c9d6f54aca043beca7d355a53f4f57327e0e"  # v2.1.35
repo = Path(__file__).resolve().parents[1]
def git(*args):
    return subprocess.check_output(["git", "-C", str(repo), *args])

paths = ["Assets/Scripts/umamusume/Gallop/Live", "Assets/Scenes", "Assets/Resources/RenderPipeline",
         "Assets/Scripts/UmaViewerBuilder.Live.cs", "Assets/Scripts/UmaSceneController.cs",
         "Assets/Scripts/UmaViewerAudio.cs", "Assets/Scripts/UI/LiveVocalSelectManager.cs"]
# Keep a reviewable, reproducible diff. Any other change (including camera code)
# or a missing part of the fix must fail the comparison.
patch = Path(__file__).with_name("live-cast.patch")
# These three files only change captions. Keep them separate from the cast/lighting fix.
labels = ["Assets/Scripts/UmaSceneController.cs", "Assets/Scripts/UI/LiveVocalSelectManager.cs",
          "Assets/Scripts/umamusume/Gallop/Live/Director.cs"]
captions = git("diff", "--no-color", "--no-ext-diff", "--full-index", "--diff-algorithm=myers",
               "--unified=0", tag, "--", *labels).decode().replace("\r\n", "\n")
assert captions == (repo/"Tools/live-labels.patch").read_text(encoding="utf-8"), "Unexpected Live UI changes"
changes = git("diff", "--no-color", "--no-ext-diff", "--full-index", "--diff-algorithm=myers",
              "--unified=0", tag, "--", *paths, *[":(exclude)" + path for path in labels]).decode().replace("\r\n", "\n")
assert changes == patch.read_text(encoding="utf-8"), "Unexpected Live changes vs " + str(patch)
ui = "Assets/Scripts/UmaViewerUI.cs"
def live(text):
    return text[text.index("    public void PlayLive()"):text.index("    void ShowLiveSelectPanel")].strip()
assert live((repo/ui).read_text(encoding="utf-8")) == live(git("show", tag+":"+ui).decode().replace("\r\n","\n"))
print("Checked", tag, "+", patch.name, "+ live-labels.patch", len(git("ls-files", "--", *paths).splitlines()), "tracked files and PlayLive")
