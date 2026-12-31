using System;
using System.IO;
using System.Security.Cryptography;
partial class Hub {
 const string EmeraldHash="916E12B7A9DDF2EEECA51135E00910F33430D2B60FA9DC668BD5C06BE65E4B05";
 static bool EmeraldSupported(string path){
  if(!String.Equals(Path.GetExtension(path),".gba",StringComparison.OrdinalIgnoreCase))return false;
  using(var f=File.OpenRead(path)){if(f.Length!=0x1000000)return false;using(var sha=SHA256.Create())return String.Equals(BitConverter.ToString(sha.ComputeHash(f)).Replace("-",""),EmeraldHash,StringComparison.Ordinal);}
 }
}
