using KenshiCore.Mods;
using KenshiCore.UI;
using KenshiCore.Utilities;
using KenshiPatcher.Meta;
using KenshiPatcher.PatchModel;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace KenshiPatcher
{
    public class PatcherService:BaseService
    {
        private Patcher KPatcher = Patcher.Instance;
        protected override void LoadMods()
        {
            try
            {
                CoreUtils.Print("Loading base game mods...");
                var repo = ModRepository.Instance;
                repo.LoadBaseGameMods();
                repo.LoadGameDirMods();
                repo.LoadWorkshopMods();
                repo.LoadSelectedMods();
                repo.excludeUnselectedMods = true;

                var mergedMods = repo.GetMergedMods();
                MetaInfo.LoadFromMods(mergedMods);
                RERepository.LoadFromMods(mergedMods);
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine("INITIALIZATION FAILED:");
                Console.Error.WriteLine(ex.ToString());
                throw;
            }
        }
        public static List<string> GetPatchMods()
        {
            _ = ModManager.Instance;

            return new[] { ModManager.gamedirModsPath, ModManager.workshopModsPath }
                .Where(root => !string.IsNullOrEmpty(root) && Directory.Exists(root))
                .SelectMany(root => Directory.EnumerateDirectories(root!))
                .SelectMany(folder => Directory.EnumerateFiles(folder, "*.mod"))
                .Where(modFile => File.Exists(Path.ChangeExtension(modFile, ".patch")))
                .ToList();
        }
        public static string[][] GetPatchInfo()
        {
            ModManager.Instance.EnsurePaths();
            ModRepository.Instance.LoadSelectedMods();
            var active = ModRepository.Instance.SelectedMods;
            var gameDir = ModManager.gamedirModsPath ?? "";

            var rows = GetPatchMods().Select(path => new[]
            {
                Path.GetFileName(path),
                File.Exists(Path.ChangeExtension(path, ".unpatched")) ? "patched" : "not patched",
                active.Contains(Path.GetFileName(path)) ? "active" : "inactive",
                path.StartsWith(gameDir, StringComparison.OrdinalIgnoreCase) ? "gamedir" : "workshop",
                path
            });

            return rows.Prepend(new[] { "Name", "State", "Active", "Source", "Path" }).ToArray();
        }


        public async Task<int> Patch(List<ModItem> allmods, bool isUpdate)
        {
            var mods = allmods.Where(m => File.Exists(m.getPatchPath())).ToList(); 
            //var mods = allmods.Where(m => File.Exists(m.getPatchPath())).OrderBy(m => ModRepository.Instance.GetLoadOrder(m)).ToList();
            if (mods.Count == 0)
            {
                UiService.ShowMessage("No mod available for patching selected", "Error", MessageBoxIcon.Error);
                return 1;
            }
            var failedMods = new List<string>();
            StringBuilder sb = new StringBuilder();
            var sw = Stopwatch.StartNew();
            foreach (var mod in mods)
            {
                bool success = await KPatcher!.RunPatchAsync(mod.GetPatchTargetPath()!, isUpdate);

                if (!success)
                    failedMods.Add(mod.Name);
            }
            if (failedMods.Count == 0)
            {
                sw.Stop();
                sb.AppendJoin(", ", mods.ConvertAll(m => m.Name));
                UiService.ShowMessage($"{sb} patched in {sw.Elapsed:mm\\:ss\\.fff}");
                return 0;   
            }
            else
            {
                sw.Stop();
                UiService.ShowMessage(
                    $"Finished with errors.\n Failed: {string.Join(", ", failedMods)} \n Read the .log file for details",
                    "Patch Errors",
                    MessageBoxIcon.Warning);
            }
            return 1;
        }

        public void ResetPatch(List<ModItem> allmods)
        {
            if (!UiService.ShowYesNoQuestion("Are you sure you want to Reset this patch?.", "are you sure?"))
                return;
            var mods = allmods.Where(m => File.Exists(m.getPatchPath())).ToList();

            if (mods.Count == 0)
            {
                UiService.ShowMessage("No patched mod selected", "Error", MessageBoxIcon.Error);
                return;
            }

            foreach (var mod in mods)
            {
                string? modPath = mod.getModFilePath();
                if (modPath == null)
                    continue;

                string dir = Path.GetDirectoryName(modPath)!;
                string modName = Path.GetFileNameWithoutExtension(modPath);

                string unpatchedPath = Path.Combine(dir, modName + ".unpatched");
                string logPath = Path.Combine(dir, modName + "_patch.log");
                string metapath = Path.Combine(dir, modName + ".meta");
                if (!File.Exists(unpatchedPath))
                {
                    //UiService.ShowMessage( $"No backup found for {modName}.mod","Error", MessageBoxIcon.Error);
                    continue;
                }

                File.Copy(unpatchedPath, modPath, overwrite: true);

                File.Delete(unpatchedPath);
                CoreUtils.EndLog();
                if (File.Exists(logPath))
                    File.Delete(logPath);
                if (File.Exists(metapath))
                    File.Delete(metapath);
            }


        }
    }
}
