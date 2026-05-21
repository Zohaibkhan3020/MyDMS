using DMS.BLL.DTOs;
using DMS.Domain.Entities;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DMS.BLL.Interfaces
{
    public interface IWorkflowService
    {
        Task<int>CreateWorkflowAsync(CreateWorkflowDto dto);
        Task<List<Workflow>>GetAllAsync(int vaultId);

        Task<WorkflowState> CreateStateAsync(CreateStateDto dto);

        Task<int>CreateTransitionAsync(CreateTransitionDto dto);

        Task StartWorkflowAsync(StartWorkflowDto dto,int userId);

        Task MoveNextAsync(WorkflowActionDto dto,int userId);
        Task<List<WorkflowState>> GetStatesAsync(int workflowId, int vaultId);

        Task<List<WorkflowTransition>> GetTransitionsAsync(int workflowId,int vaultId);
        
    }
}
