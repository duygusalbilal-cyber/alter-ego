using System;
using System.IO;
using AlterEgo.Data;
using AlterEgo.Models;
using AlterEgo.Services;
using Xunit;
public sealed class MemoryServiceTests
{
 [Fact] public void ConsentAndCrud() {
  var path=Path.Combine(Path.GetTempPath(),Guid.NewGuid()+".db");
  try {
   var repo=new CharacterRepository(path); var c=new Character{Name="Memory test"}; repo.Save(c);
   var service=new MemoryService(path);
   Assert.Throws<InvalidOperationException>(()=>service.Add(c.Id,"Private",false));
   Assert.Throws<ArgumentException>(()=>service.Add(c.Id," ",true));
   service.Add(c.Id,"Approved",true); var m=Assert.Single(service.List(c.Id));
   Assert.Throws<InvalidOperationException>(()=>service.Update(c.Id,m.Id,"Changed",false));
   service.Update(c.Id,m.Id,"Changed",true); Assert.Equal("Changed",Assert.Single(repo.Memories(c.Id)).Content);
   service.Delete(c.Id,m.Id); Assert.Empty(service.List(c.Id));
   service.Add(c.Id,"Again",true); service.Clear(c.Id); Assert.Empty(service.List(c.Id));
  } finally { Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools(); File.Delete(path); }
 }
}
