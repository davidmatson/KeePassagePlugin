namespace KeePassagePlugin
{
    struct ValidationResult
    {
        public bool IsValid;
        public string Error;

        public static ValidationResult CreateValid()
        {
            return new ValidationResult { IsValid = true };
        }

        public static ValidationResult CreateInvalid(string error = null)
        {
            return new ValidationResult { IsValid = false, Error = error };
        }
    }
}
