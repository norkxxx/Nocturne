using Nocturne.Recovery;
using System.Text;
Console.OutputEncoding=Encoding.UTF8;
try{
    if(args.Length==2&&args[0]=="--verify")return Installation.Verify(Path.GetFullPath(args[1]));
    if(args.Length==1&&args[0]=="--self-test"){Verify.Run();return 0;}
    if(args.Length!=2||args[0] is not ("--check" or "--copy")){
        Console.WriteLine("dotnet Nocturne.Profile.dll --verify|--check|--copy <SPT root>");return 2;
    }
    Console.WriteLine(ProfileCopy.Run(Path.GetFullPath(args[1]),args[0]=="--copy"));return 0;
}catch(Exception e){
    Console.Error.WriteLine("СТОП. Рабочие профили не менялись. "+(e is InvalidDataException or DirectoryNotFoundException?e.Message:e.GetType().Name));
    return 1;
}
