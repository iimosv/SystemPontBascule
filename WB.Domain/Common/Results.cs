namespace WB.Domain.Common
{ 
    public class Result<T>
{
    // CONSTRUCTOR privé,  on ne peut créer un Result qu'avec les méthodes statiques
    private Result(bool isSuccess, T? value, string error)
    {
        IsSuccess = isSuccess;
        Value = value;
        Error = error;
    }

    public bool IsSuccess { get; }
    public T? Value { get; }  // data if success
    public string Error { get; } = string.Empty; // error if failed 

    // methode pour creer un resultat de succés 
    public static Result<T> Success(T value) =>
        new Result<T>(true, value, string.Empty);

    // Méthode pour créer un résultat d'échec
    public static Result<T> Failure(string error) =>
        new Result<T>(false, default, error);
}

    //operation qui retournent rien 
    public class Result
    {
        private Result(bool isSuccess, string error)
        {
            IsSuccess = isSuccess;
            Error = error;
        }

        public bool IsSuccess { get; }
        public string Error { get; } = string.Empty;

        public static Result Success() => new Result(true, string.Empty);
         public static Result Failure(string error) => new Result(false, error);
    }
}




