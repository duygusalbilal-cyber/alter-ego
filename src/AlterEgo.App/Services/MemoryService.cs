using System;
using System.Collections.Generic;
using System.Linq;
using AlterEgo.Data;
namespace AlterEgo.Services;
public sealed record StoredMemory(long Id,string Content);
public sealed class MemoryService
{
 private readonly CharacterRepository repo;
 public MemoryService(string? path=null) { repo=new CharacterRepository(path); }
 public List<StoredMemory> List(string characterId)=>repo.Memories(characterId).Select(x=>new StoredMemory(x.Id,x.Content)).Reverse().ToList();
 private static string Validate(string content,bool consent) {
  if(!consent) throw new InvalidOperationException("Kullanıcı onayı gerekli.");
  content=content.Trim(); if(content.Length==0 || content.Length>4000) throw new ArgumentException("Hafıza 1-4000 karakter olmalıdır."); return content;
 }
 public void Add(string characterId,string content,bool consent)=>repo.AddMemory(characterId,Validate(content,consent),consent);
 public void Update(string characterId,long id,string content,bool consent)=>repo.UpdateMemory(characterId,id,Validate(content,consent));
 public void Delete(string characterId,long id)=>repo.DeleteMemory(characterId,id);
 public void Clear(string characterId)=>repo.ClearMemories(characterId);
}
