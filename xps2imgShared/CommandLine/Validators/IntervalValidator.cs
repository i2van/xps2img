using System;

using CommandLine.Validation;

namespace Xps2Img.Shared.CommandLine.Validators
{
    public class IntervalValidator : ValidatorBase
    {
        private readonly int _minValue;
        private Exception _exception;

        protected IntervalValidator(int minValue) =>
            _minValue = minValue;

        protected override string Message =>
            _exception.Message;

        protected override bool IsValid(string value)
        {
            try
            {
                IntervalParser.Parse(value, _minValue);
            }
            catch (Exception e)
            {
                _exception = e;
                return false;
            }

            return true;
        }
    }
}
