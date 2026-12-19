partial class Studio{
 record HistoryPack(int Version,List<Entry> Diary,List<string> Completed,List<string> Favorites,List<string> Excluded);
 HistoryPack Pack()=>new(1,cfg.Log,cfg.Completed.Concat(cfg.Log.Where(x=>x.Date>cfg.SkipBefore).Select(x=>x.File)).Distinct(CI).ToList(),cfg.Star,cfg.Block);
 void MergePack(HistoryPack p){
 if(p?.Version!=1||p.Diary==null||p.Completed==null||p.Favorites==null||p.Excluded==null||p.Diary.Any(x=>x==null||string.IsNullOrEmpty(x.File)||string.IsNullOrEmpty(x.Session)||x.Seconds<0)||p.Completed.Concat(p.Favorites).Concat(p.Excluded).Any(string.IsNullOrWhiteSpace))throw new InvalidDataException("Некорректный файл данных");
 cfg.Log=cfg.Log.Union(p.Diary).OrderBy(x=>x.Date).ToList();cfg.Completed=cfg.Completed.Union(p.Completed,CI).ToList();cfg.Star=cfg.Star.Union(p.Favorites,CI).ToList();cfg.Block=cfg.Block.Union(p.Excluded,CI).ToList();}
 void Transfer(bool read){
 try{if(!read){var d=new Microsoft.Win32.SaveFileDialog{FileName="GestureStudio-history-"+DateTime.Now.ToString("yyyyMMdd"),Filter="Gesture Studio |*.json"};if(d.ShowDialog(this)!=true)return;
 File.WriteAllText(d.FileName,JsonSerializer.Serialize(Pack()));Info("Сохранены дневник, нарисованные, избранное и исключения.");return;}
 var open=new Microsoft.Win32.OpenFileDialog{Filter="Данные Gesture Studio|*.json;*.zip"};if(open.ShowDialog(this)!=true)return;
 HistoryPack p;
 if(open.FileName.EndsWith(".zip",StringComparison.OrdinalIgnoreCase)){
 using var z=ZipFile.OpenRead(open.FileName);var item=z.GetEntry("settings.json")??throw new InvalidDataException("Нет settings.json");
 using var stream=item.Open();var old=JsonSerializer.Deserialize<Settings>(stream,Data.opt);
 p=new(1,old.Log,old.Completed.Concat(old.Log.Where(x=>x.Date>old.SkipBefore).Select(x=>x.File)).Distinct(CI).ToList(),old.Star,old.Block);}
 else p=JsonSerializer.Deserialize<HistoryPack>(File.ReadAllText(open.FileName));
 if(MessageBox.Show(this,$"Добавить данные без повторов?\nДневник — {p.Diary.Count}\nНарисованные — {p.Completed.Count}\nИзбранное — {p.Favorites.Count}\nИсключения — {p.Excluded.Count}",Title,MessageBoxButton.YesNo)!=MessageBoxResult.Yes)return;
 Data.Write("before-import",cfg);MergePack(p);Save();Info("Данные объединены.");}catch(Exception ex){Info(ex.Message);}}
}