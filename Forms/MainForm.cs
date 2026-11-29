using KenshiCore.Mods;
using KenshiCore.ReverseEngineering;
using KenshiCore.UI;
using KenshiCore.Utilities;
using ScintillaNET;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing.Interop;
using System.IO;
using KenshiPatcher.PatchModel;
using System.Linq;
using System.Security.Cryptography.Xml;
using System.Security.Policy;
using System.Text;
using KenshiPatcher.Meta;

namespace KenshiPatcher.Forms
{
    public class MainForm : ProtoMainForm
    {
        public MainForm():base(new PatcherService())
        {

            Text = "Kenshi Patcher";
            Width = 800;
            Height = 500;
            ThemeManager.Set(
                new AppTheme
                {
                    Background = Color.FromArgb(unchecked((int)0xFF2F2A24)),
                    Secondary = Color.FromArgb(unchecked((int)0xFF4C433A)),
                    Foreground = Color.FromArgb(unchecked((int)0xFFE9E4D7))
                });
            ReverseEngineerRepository.Instance.ignoreKenshiFixer = false;
            AddColumn("Patch Status", mod => getPatchStatus(mod),150);

            AddToggle("Also save Update Delta", "update_delta");

            AddButton("Patch it!", PatchItClick);
            AddButton("Reset Patch", ResetPatchClick);
            AddButton("Update Patch", UpdateItClick);
            AddButton("Update All", UpdateAll);
            KPatcherConfigForm.Initialize();
            //should always run
            AddShowAction(_ => RefreshSelectedModInfo());
        }
        
        private string getPatchStatus(ModItem mod)
        {
            string? modpath = mod.getModFilePath()!;
            if (modpath == null)
                return "deleted";
            string dir = Path.GetDirectoryName(modpath)!;
            string modName = Path.GetFileNameWithoutExtension(modpath);

            string patchPath = Path.Combine(dir, modName + ".patch");
            string unpatchedPath = Path.Combine(dir, modName + ".unpatched");
            if (!File.Exists(patchPath))
                return "_";
            return (File.Exists(unpatchedPath) ? "patched already" : "not patched");
        }
        private void PatchItClick(object? sender, EventArgs e)
        {
            if (!UiService.ShowYesNoQuestion("Unless you are planning on importing or a new save, consider Updating instead.","are you sure?"))
                return;
            Patch(getSelectedMods(), false);
        }
        private void UpdateItClick(object? sender, EventArgs e)
        {
            Patch(getSelectedMods(),true);
        }
        private void UpdateAll(object? sender, EventArgs e)
        {
            Patch(ModRepository.Instance.GetMergedMods().Values.ToList(), true);
        }
        private async void Patch(List<ModItem> allmods, bool isUpdate)
        {
            await ((PatcherService)service).Patch(allmods, isUpdate);

            var logForm = getLogForm();
            logForm.Reset();

            RefreshColumn(2);
            RefreshSelectedModInfo();
        }
        private void ResetPatchClick(object? sender, EventArgs e)
        {
            ((PatcherService)service).ResetPatch(getSelectedMods());
            RefreshColumn(2);
            RefreshSelectedModInfo();
        }
        private void ShowModInfo(ModItem mod)
        {
            ReverseEngineer re = new ReverseEngineer(mod.Name);
            string modPath = mod.getModFilePath()!;
            var logform = getLogForm();
            if ((logform == null)|| (modPath == null)) return;
            try
            {
                re.LoadModFile(modPath);
            }
            catch (UnsupportedModFileException ex)
            {
                CoreUtils.Print($"Error loading mod file for {mod.Name}: {ex.Message}");
                logform.LogString($"Error loading mod file for {mod.Name}: {ex.Message}");
                return;
            }
            string headerText = CoreUtils.GetFormatter().GetHeaderAsString(re.modData);
            // Always run UI updates on the UI thread
            string? patchLog =CoreUtils.GetFileAsText(Path.ChangeExtension(modPath, null) + "_patch.log");
            void UpdateUi()
            {
                logform.LogString(headerText);
                if(patchLog != null){
                    logform.LogString($"Patch Log for {mod.Name}:{Environment.NewLine}",Color.Blue);
                    logform.LogString($"{patchLog+ Environment.NewLine}", Color.AliceBlue);
                }
                logform.LogString(BuildMissingDependenciesList(re), Color.Red);
                logform.LogString(BuildMissingReferencesList(re), Color.IndianRed);
                logform.Refresh();
            }
            if (logform.InvokeRequired)
                logform.BeginInvoke((Action)UpdateUi);
            else
                UpdateUi();
        }
        private void RefreshSelectedModInfo()
        {
            var mods = getSelectedMods();

            foreach (var mod in mods)
            {
                ShowModInfo(mod);
            }
        }
        private string BuildMissingDependenciesList(ReverseEngineer re)
        {
            var missing = re.getDependenciesAsList()
                .Where(item => !mergedMods.ContainsKey(item))
                .ToList();

            return $"not found Dependencies : {(missing.Count == 0 ? "none" : string.Join("|", missing))}\n";
        }
        private string BuildMissingReferencesList(ReverseEngineer re)
        {
            var missing = re.getReferencesAsList()
                .Where(item => !mergedMods.ContainsKey(item))
                .ToList();

            return $"not found References : {(missing.Count == 0 ? "none" : string.Join("|", missing))}\n";
        }
    }
}
