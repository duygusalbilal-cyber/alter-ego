using System;
using System.IO;
using AlterEgo.Data;
using AlterEgo.Models;
using Xunit;
public sealed class RepositoryTests
{
 [Fact] public void PersistenceAndCascade() {
  var path=Path.Combine(Path.GetTempPath(),Guid.NewGuid()+".db");
  try {
   var repo=new CharacterRepository(path); var item=new Character {Name="Test",Category="Anime"}; repo.Save(item);
   repo=new CharacterRepository(path); Assert.Single(repo.List()); item.Name="Updated"; repo.Save(item); Assert.Equal("Updated",Assert.Single(repo.List()).Name);
   repo.Favorite(item.Id,true); Assert.Single(repo.List(favorites:true));
   var chat=repo.NewConversation(item.Id,"Test"); repo.AddMessage(chat,"user","Hello"); Assert.Single(repo.Messages(chat));
   Assert.Throws<InvalidOperationException>(()=>repo.AddMemory(item.Id,"Private",false)); repo.AddMemory(item.Id,"Approved",true); Assert.Single(repo.Memories(item.Id));
   repo.Delete(item.Id); Assert.Empty(repo.List()); Assert.Empty(repo.Messages(chat)); Assert.Empty(repo.Memories(item.Id));
  } finally { Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools(); File.Delete(path); }
 }
}