using System;
using System.Net;
using IrMailSystem.Shared.Constants;

namespace IrMailSystem.Shared.Exceptions
{
    /// <summary>
    /// Base exception for business/domain errors which carries an HTTP status code and a message code
    /// so middleware can map it to a proper API response without a large switch statement.
    /// </summary>
    public class BusinessException : Exception
    {
        public HttpStatusCode StatusCode { get; }
        public string MessageCode { get; }
        public object? Details { get; }

        public BusinessException(HttpStatusCode statusCode = HttpStatusCode.BadRequest, string messageCode = MessageCodes.Common.Error, string? message = null, object? details = null)
            : base(message)
        {
            StatusCode = statusCode;
            MessageCode = messageCode;
            Details = details;
        }

        public BusinessException(string? message, HttpStatusCode statusCode, string messageCode, object? details = null)
            : this(statusCode, messageCode, message, details)
        {
        }
    }

    public class BadRequestException : BusinessException
    {
        public BadRequestException() : base(HttpStatusCode.BadRequest, MessageCodes.Common.InvalidRequest) { }
        public BadRequestException(string message) : base(HttpStatusCode.BadRequest, MessageCodes.Common.InvalidRequest, message) { }
        public BadRequestException(string message, object? details) : base(HttpStatusCode.BadRequest, MessageCodes.Common.InvalidRequest, message, details) { }
    }

    public class DomainValidationException : BusinessException
    {
        public DomainValidationException() : base(HttpStatusCode.UnprocessableEntity, MessageCodes.Common.InvalidRequest) { }
        public DomainValidationException(string message) : base(HttpStatusCode.UnprocessableEntity, MessageCodes.Common.InvalidRequest, message) { }
        public DomainValidationException(string message, Exception inner) : base(HttpStatusCode.UnprocessableEntity, MessageCodes.Common.InvalidRequest, message, inner) { }
    }

    public class NotFoundException : BusinessException
    {
        public NotFoundException() : base(HttpStatusCode.NotFound, MessageCodes.Common.NotFound) { }
        public NotFoundException(string message) : base(HttpStatusCode.NotFound, MessageCodes.Common.NotFound, message) { }
        public NotFoundException(string message, Exception inner) : base(HttpStatusCode.NotFound, MessageCodes.Common.NotFound, message, inner) { }
    }

    public class ConflictException : BusinessException
    {
        public ConflictException() : base(HttpStatusCode.Conflict, MessageCodes.Common.Failed) { }
        public ConflictException(string message) : base(HttpStatusCode.Conflict, MessageCodes.Common.Failed, message) { }
        public ConflictException(string message, Exception inner) : base(HttpStatusCode.Conflict, MessageCodes.Common.Failed, message, inner) { }
    }

    public class FileHandleException : BusinessException
    {
        public FileHandleException() : base(HttpStatusCode.BadRequest, MessageCodes.Common.FileHandleError) { }
        public FileHandleException(string message) : base(HttpStatusCode.BadRequest, MessageCodes.Common.FileHandleError, message) { }
        public FileHandleException(string message, object? details) : base(HttpStatusCode.BadRequest, MessageCodes.Common.FileHandleError, message, details) { }
        public FileHandleException(string message, Exception inner) : base(HttpStatusCode.BadRequest, MessageCodes.Common.FileHandleError, message, inner) { }
    }

    public class DatabaseException : BusinessException
    {
        public DatabaseException() : base(HttpStatusCode.Conflict, MessageCodes.Common.Error) { }
        public DatabaseException(string message) : base(HttpStatusCode.Conflict, MessageCodes.Common.Error, message) { }
        public DatabaseException(string message, object? details) : base(HttpStatusCode.Conflict, MessageCodes.Common.Error, message, details) { }
    }

    public class ServiceUnavailableException : BusinessException
    {
        public ServiceUnavailableException() : base(HttpStatusCode.ServiceUnavailable, MessageCodes.Common.Error) { }
        public ServiceUnavailableException(string message) : base(HttpStatusCode.ServiceUnavailable, MessageCodes.Common.Error, message) { }
    }

    public class NotImplementedBusinessException : BusinessException
    {
        public NotImplementedBusinessException() : base(HttpStatusCode.NotImplemented, MessageCodes.Common.Error) { }
        public NotImplementedBusinessException(string message) : base(HttpStatusCode.NotImplemented, MessageCodes.Common.Error, message) { }
    }

    public class UnauthorizedException : BusinessException
    {
        public UnauthorizedException() : base(HttpStatusCode.Unauthorized, MessageCodes.Common.Unauthorized) { }
        public UnauthorizedException(string message) : base(HttpStatusCode.Unauthorized, MessageCodes.Common.Unauthorized, message) { }
    }
}
