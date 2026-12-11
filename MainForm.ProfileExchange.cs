using System; using System.IO; using System.Windows.Forms;
namespace SfAutoClicker { sealed partial class MainForm {
 void ImportNamedProfile() {
  if(!profileStorageAvailable){AddLog(L.Tr("ui.profiles_could_not_be_read_the_existing_file_is_protected_from_being_overwr"));return;}
  using(var dialog=new OpenFileDialog{Filter="JSON profile (*.json)|*.json",CheckFileExists=true,Multiselect=false}){
   if(dialog.ShowDialog(this)!=DialogResult.OK)return;
   try { var p=Disk.Load<NamedProfile>(dialog.FileName); if(p==null || p.Settings==null || String.IsNullOrWhiteSpace(p.Name) || p.Name.Length>100)throw new InvalidDataException("Invalid named profile"); p.Settings.Normalize();
    var old=store.Profiles.Find(delegate(NamedProfile n){return String.Equals(n.Name,p.Name,StringComparison.OrdinalIgnoreCase);});
    if(old!=null){if(MessageBox.Show(this,L.Tr("ui.overwrite_profile"),L.Tr("ui.profiles_2"),MessageBoxButtons.YesNo)!=DialogResult.Yes)return;old.Settings=p.Settings;if(String.Equals(store.Active,old.Name,StringComparison.OrdinalIgnoreCase))store.Active="";}else store.Profiles.Add(p);
    RefreshProfileHeader(); SaveSettings(true); AddLog(L.Tr("ui.profile_imported")+p.Name);
   }catch(Exception ex){MessageBox.Show(this,ex.Message,L.Tr("ui.import_profile"));}
  }
 }
 void ExportNamedProfile(NamedProfile profile){using(var dialog=new SaveFileDialog{Filter="JSON profile (*.json)|*.json",DefaultExt="json",AddExtension=true,FileName="profile.json",OverwritePrompt=true}){if(dialog.ShowDialog(this)!=DialogResult.OK)return;try{string path=Path.GetFullPath(dialog.FileName);if(String.Equals(path,ProfileStore.Location,StringComparison.OrdinalIgnoreCase))throw new IOException("Cannot export over the active profile store");Disk.Save(path,profile);AddLog(L.Tr("ui.profile_exported")+profile.Name);}catch(Exception ex){MessageBox.Show(this,ex.Message,L.Tr("ui.export_profile"));}}}
} }