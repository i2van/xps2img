using System;

using CommandLine.Interfaces;

namespace CommandLine.Validation
{
    public abstract class ValidatorBase: IValidator
    {
        public virtual void Validate(string value) => Validate(value, null);

        public virtual void Validate(string value, Func<string, bool> validationPredicate)
        {
            if (!IsValid(value) || validationPredicate?.Invoke(value) == false)
            {
                throw new ValidationException(Message);
            }
        }

        protected abstract string Message { get; }

        protected abstract bool IsValid(string value);
    }
}