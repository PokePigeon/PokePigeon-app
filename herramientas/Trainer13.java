import com.dabomstew.pkrandom.romhandlers.*;
import com.dabomstew.pkrandom.pokemon.*;
import java.util.*;
public class Trainer13 {
 public static void main(String[] args) throws Exception {
  String input=args[0], output=args[1]; int percentage=Integer.parseInt(args[2]); long seed=Long.parseLong(args[3]);
  if(percentage<0||percentage>100) throw new IllegalArgumentException("Fuera de rango");
  Gen7RomHandler.Factory factory=new Gen7RomHandler.Factory();
  if(!factory.isLoadable(input))System.exit(3);
  RomHandler h=factory.create(new Random(seed));if(!h.loadRom(input))throw new Exception("No se pudo abrir la ROM");
  List<Trainer> trainers=h.getTrainers(); Random r=new Random(seed); int count=0,total=0;
  for(Trainer t:trainers)for(TrainerPokemon p:t.pokemon){boolean yes=r.nextInt(100)<percentage; p.IVs=(p.IVs & ~(1<<30))|(yes?(1<<30):0);total++;if(yes)count++;}
  h.setTrainers(trainers,false); if(!h.saveRomFile(output,seed))throw new Exception("No se pudo guardar la ROM");
  RomHandler check=factory.create(new Random(seed)); if(!check.loadRom(output))throw new Exception("No se pudo verificar la ROM guardada"); int actual=0, verified=0; for(Trainer t:check.getTrainers())for(TrainerPokemon p:t.pokemon){verified++;if((p.IVs & (1<<30))!=0)actual++;} if(actual!=count||verified!=total)throw new Exception("No coinciden los indicadores shiny"); System.out.println("SHINY "+count+"/"+total);
 }
}



